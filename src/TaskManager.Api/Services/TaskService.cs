using Microsoft.EntityFrameworkCore;
using TaskManager.Api.Data;
using TaskManager.Api.DTOs;
using TaskManager.Api.Models;

namespace TaskManager.Api.Services;

public class TaskService(TaskManagerDbContext dbContext, TimeProvider timeProvider)
{
    public async Task<IReadOnlyList<TaskResponseDto>> GetAllAsync(
        bool includeArchived,
        CancellationToken cancellationToken = default)
    {
        var tasks = await dbContext.TaskItems
            .AsNoTracking()
            .Where(item => includeArchived || !item.IsArchived)
            .OrderByDescending(item => item.CreatedAt)
            .ToListAsync(cancellationToken);

        var now = timeProvider.GetUtcNow();
        return tasks.Select(item => TaskResponseDto.FromEntity(item, now)).ToList();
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

    private static TaskPriority RequirePriority(TaskPriority? priority) =>
        priority ?? throw new ArgumentException("Priority is required.", nameof(priority));
}
