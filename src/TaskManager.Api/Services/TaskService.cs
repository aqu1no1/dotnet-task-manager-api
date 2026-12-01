using Microsoft.EntityFrameworkCore;
using TaskManager.Api.Data;
using TaskManager.Api.DTOs;
using TaskManager.Api.Models;

namespace TaskManager.Api.Services;

public class TaskService(TaskManagerDbContext dbContext, TimeProvider timeProvider)
{
    public async Task<PagedResponseDto<TaskResponseDto>> ListAsync(
        TaskListQuery query,
        CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        var tasks = dbContext.TaskItems
            .AsNoTracking()
            .Where(item => item.IsArchived == query.Archived);

        if (query.Status is { } status)
        {
            tasks = tasks.Where(item => item.Status == status);
        }

        if (query.Priority is { } priority)
        {
            tasks = tasks.Where(item => item.Priority == priority);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            tasks = tasks.Where(item =>
                item.Title.ToLower().Contains(term)
                || (item.Description != null && item.Description.ToLower().Contains(term)));
        }

        if (query.Overdue)
        {
            tasks = WhereOverdue(tasks, now);
        }

        var totalCount = await tasks.CountAsync(cancellationToken);
        var page = await ApplySort(tasks, query.Sort)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResponseDto<TaskResponseDto>
        {
            Items = page.Select(item => TaskResponseDto.FromEntity(item, now)).ToList(),
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<TaskSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        var active = dbContext.TaskItems.AsNoTracking().Where(item => !item.IsArchived);

        var byStatus = await active
            .GroupBy(item => item.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(entry => entry.Status, entry => entry.Count, cancellationToken);

        return new TaskSummaryDto
        {
            Total = byStatus.Values.Sum(),
            Pending = byStatus.GetValueOrDefault(TaskItemStatus.Pending),
            InProgress = byStatus.GetValueOrDefault(TaskItemStatus.InProgress),
            Completed = byStatus.GetValueOrDefault(TaskItemStatus.Completed),
            Cancelled = byStatus.GetValueOrDefault(TaskItemStatus.Cancelled),
            Overdue = await WhereOverdue(active, now).CountAsync(cancellationToken),
            Archived = await dbContext.TaskItems.CountAsync(item => item.IsArchived, cancellationToken)
        };
    }

    public async Task<TaskResponseDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var task = await dbContext.TaskItems
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

        return task is null ? null : TaskResponseDto.FromEntity(task, timeProvider.GetUtcNow());
    }

    public async Task<TaskResponseDto> CreateAsync(CreateTaskDto dto, CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        var task = new TaskItem(dto.Title, RequirePriority(dto.Priority), now, dto.Description, dto.DueDate);

        dbContext.TaskItems.Add(task);
        await dbContext.SaveChangesAsync(cancellationToken);

        return TaskResponseDto.FromEntity(task, now);
    }

    public Task<TaskResponseDto?> UpdateAsync(Guid id, UpdateTaskDto dto, CancellationToken cancellationToken = default) =>
        ChangeAsync(
            id,
            (task, now) => task.UpdateDetails(dto.Title, RequirePriority(dto.Priority), now, dto.Description, dto.DueDate),
            cancellationToken);

    public Task<TaskResponseDto?> ChangeStatusAsync(
        Guid id,
        TaskItemStatus status,
        CancellationToken cancellationToken = default) =>
        ChangeAsync(id, (task, now) => task.TransitionTo(status, now), cancellationToken);

    public Task<TaskResponseDto?> ArchiveAsync(Guid id, CancellationToken cancellationToken = default) =>
        ChangeAsync(id, (task, now) => task.Archive(now), cancellationToken);

    public Task<TaskResponseDto?> UnarchiveAsync(Guid id, CancellationToken cancellationToken = default) =>
        ChangeAsync(id, (task, now) => task.Unarchive(now), cancellationToken);

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var task = await dbContext.TaskItems.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (task is null)
        {
            return false;
        }

        task.EnsureCanBeDeleted();
        dbContext.TaskItems.Remove(task);
        await dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    private async Task<TaskResponseDto?> ChangeAsync(
        Guid id,
        Action<TaskItem, DateTimeOffset> change,
        CancellationToken cancellationToken)
    {
        var task = await dbContext.TaskItems.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (task is null)
        {
            return null;
        }

        var now = timeProvider.GetUtcNow();
        change(task, now);
        await dbContext.SaveChangesAsync(cancellationToken);

        return TaskResponseDto.FromEntity(task, now);
    }

    private static IQueryable<TaskItem> WhereOverdue(IQueryable<TaskItem> tasks, DateTimeOffset now) =>
        tasks.Where(item =>
            (item.Status == TaskItemStatus.Pending || item.Status == TaskItemStatus.InProgress)
            && item.DueDate != null
            && item.DueDate < now);

    private static IQueryable<TaskItem> ApplySort(IQueryable<TaskItem> tasks, TaskSort sort) => sort switch
    {
        TaskSort.DueDate => tasks
            .OrderBy(item => item.DueDate == null)
            .ThenBy(item => item.DueDate)
            .ThenByDescending(item => item.CreatedAt)
            .ThenBy(item => item.Id),
        TaskSort.CompletedAt => tasks
            .OrderBy(item => item.CompletedAt == null)
            .ThenByDescending(item => item.CompletedAt)
            .ThenBy(item => item.Id),
        _ => tasks
            .OrderByDescending(item => item.CreatedAt)
            .ThenBy(item => item.Id)
    };

    private static TaskPriority RequirePriority(TaskPriority? priority) =>
        priority ?? throw new ArgumentException("Priority is required.", nameof(priority));
}
