using Microsoft.EntityFrameworkCore;
using TaskManager.Api.Common.Errors;
using TaskManager.Api.Data;
using TaskManager.Api.DTOs;
using TaskManager.Api.Models;
using TaskManager.Api.Services;

namespace TaskManager.UnitTests.Services;

public class TaskServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly string databaseName = Guid.NewGuid().ToString();
    private readonly FixedTimeProvider clock = new(Now);

    [Fact]
    public async Task CreateAsync_WithValidDto_ShouldPersistPendingTask()
    {
        var service = CreateService();

        var created = await service.CreateAsync(new CreateTaskDto
        {
            Title = "  Estudar C#  ",
            Priority = TaskPriority.High
        });

        await using var context = CreateContext();
        var stored = await context.TaskItems.SingleAsync(item => item.Id == created.Id);
        Assert.Equal("Estudar C#", stored.Title);
        Assert.Equal(TaskItemStatus.Pending, stored.Status);
        Assert.Equal(Now, stored.CreatedAt);
        Assert.Null(stored.CompletedAt);
    }

    [Fact]
    public async Task CreateAsync_WithoutPriority_ShouldFail()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateAsync(new CreateTaskDto { Title = "Estudar C#" }));
    }

    [Fact]
    public async Task ChangeStatusAsync_ToCompleted_ShouldSetCompletedAtFromClock()
    {
        var service = CreateService();
        var created = await CreateTaskAsync(service);
        clock.Now = Now.AddHours(2);

        var completed = await service.ChangeStatusAsync(created.Id, TaskItemStatus.Completed);

        Assert.NotNull(completed);
        Assert.Equal(Now.AddHours(2), completed.CompletedAt);
        await using var context = CreateContext();
        var stored = await context.TaskItems.SingleAsync(item => item.Id == created.Id);
        Assert.Equal(Now.AddHours(2), stored.CompletedAt);
    }

    [Fact]
    public async Task ChangeStatusAsync_WhenTransitionIsNotAllowed_ShouldFailAndKeepStoredTask()
    {
        var service = CreateService();
        var created = await CreateTaskAsync(service);
        await service.ChangeStatusAsync(created.Id, TaskItemStatus.Cancelled);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.ChangeStatusAsync(created.Id, TaskItemStatus.Completed));

        await using var context = CreateContext();
        var stored = await context.TaskItems.SingleAsync(item => item.Id == created.Id);
        Assert.Equal(TaskItemStatus.Cancelled, stored.Status);
        Assert.Null(stored.CompletedAt);
    }

    [Fact]
    public async Task UpdateAsync_WhenTaskIsArchived_ShouldFail()
    {
        var service = CreateService();
        var created = await CreateTaskAsync(service);
        await service.ChangeStatusAsync(created.Id, TaskItemStatus.Completed);
        await service.ArchiveAsync(created.Id);

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.UpdateAsync(created.Id, new UpdateTaskDto
        {
            Title = "Novo título",
            Priority = TaskPriority.Low
        }));
    }

    [Fact]
    public async Task GetAllAsync_ByDefault_ShouldHideArchivedTasks()
    {
        var service = CreateService();
        var open = await CreateTaskAsync(service);
        var archived = await CreateTaskAsync(service);
        await service.ChangeStatusAsync(archived.Id, TaskItemStatus.Completed);
        await service.ArchiveAsync(archived.Id);

        var visible = await service.GetAllAsync(includeArchived: false);
        var all = await service.GetAllAsync(includeArchived: true);

        Assert.Equal(open.Id, Assert.Single(visible).Id);
        Assert.Equal(2, all.Count);
    }

    [Fact]
    public async Task GetByIdAsync_WhenTaskIsOverdue_ShouldReportIt()
    {
        var service = CreateService();
        var created = await service.CreateAsync(new CreateTaskDto
        {
            Title = "Estudar C#",
            Priority = TaskPriority.Medium,
            DueDate = Now.AddDays(1)
        });
        clock.Now = Now.AddDays(2);

        var task = await service.GetByIdAsync(created.Id);

        Assert.NotNull(task);
        Assert.True(task.IsOverdue);
    }

    [Fact]
    public async Task DeleteAsync_WhenTaskExists_ShouldRemoveIt()
    {
        var service = CreateService();
        var created = await CreateTaskAsync(service);

        var deleted = await service.DeleteAsync(created.Id);

        Assert.True(deleted);
        await using var context = CreateContext();
        Assert.False(await context.TaskItems.AnyAsync(item => item.Id == created.Id));
    }

    [Fact]
    public async Task DeleteAsync_WhenTaskIsArchived_ShouldFailAndKeepIt()
    {
        var service = CreateService();
        var created = await CreateTaskAsync(service);
        await service.ChangeStatusAsync(created.Id, TaskItemStatus.Completed);
        await service.ArchiveAsync(created.Id);

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(created.Id));

        await using var context = CreateContext();
        Assert.True(await context.TaskItems.AnyAsync(item => item.Id == created.Id));
    }

    [Fact]
    public async Task DeleteAsync_WhenTaskDoesNotExist_ShouldReturnFalse()
    {
        var service = CreateService();

        Assert.False(await service.DeleteAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Operations_WhenTaskDoesNotExist_ShouldReturnNull()
    {
        var service = CreateService();
        var id = Guid.NewGuid();

        Assert.Null(await service.GetByIdAsync(id));
        Assert.Null(await service.ChangeStatusAsync(id, TaskItemStatus.InProgress));
        Assert.Null(await service.ArchiveAsync(id));
        Assert.Null(await service.UnarchiveAsync(id));
        Assert.Null(await service.UpdateAsync(id, new UpdateTaskDto { Title = "Estudar C#", Priority = TaskPriority.Low }));
    }

    private static Task<TaskResponseDto> CreateTaskAsync(TaskService service) =>
        service.CreateAsync(new CreateTaskDto { Title = "Estudar C#", Priority = TaskPriority.Medium });

    private TaskService CreateService() => new(CreateContext(), clock);

    private TaskManagerDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<TaskManagerDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options);
}
