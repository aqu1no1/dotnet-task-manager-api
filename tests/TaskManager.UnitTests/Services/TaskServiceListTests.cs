using Microsoft.EntityFrameworkCore;
using TaskManager.Api.Data;
using TaskManager.Api.DTOs;
using TaskManager.Api.Models;
using TaskManager.Api.Services;

namespace TaskManager.UnitTests.Services;

public class TaskServiceListTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly string databaseName = Guid.NewGuid().ToString();
    private readonly FixedTimeProvider clock = new(Now);

    [Fact]
    public async Task ListAsync_ByDefault_ShouldReturnOnlyActiveTasksNewestFirst()
    {
        var service = CreateService();
        var older = await CreateAsync(service, "Tarefa antiga");
        clock.Now = Now.AddMinutes(1);
        var newer = await CreateAsync(service, "Tarefa nova");
        var archived = await CreateAsync(service, "Tarefa arquivada");
        await service.ChangeStatusAsync(archived.Id, TaskItemStatus.Completed);
        await service.ArchiveAsync(archived.Id);

        var result = await service.ListAsync(new TaskListQuery());

        Assert.Equal(new[] { newer.Id, older.Id }, result.Items.Select(task => task.Id));
        Assert.Equal(2, result.TotalCount);
    }

    [Fact]
    public async Task ListAsync_WithArchived_ShouldReturnOnlyArchivedTasks()
    {
        var service = CreateService();
        await CreateAsync(service, "Tarefa ativa");
        var archived = await CreateAsync(service, "Tarefa arquivada");
        await service.ChangeStatusAsync(archived.Id, TaskItemStatus.Completed);
        await service.ArchiveAsync(archived.Id);

        var result = await service.ListAsync(new TaskListQuery { Archived = true });

        Assert.Equal(archived.Id, Assert.Single(result.Items).Id);
    }

    [Fact]
    public async Task ListAsync_WithPage_ShouldReturnThatPageAndTotals()
    {
        var service = CreateService();
        for (var index = 0; index < 5; index++)
        {
            clock.Now = Now.AddMinutes(index);
            await CreateAsync(service, $"Tarefa {index}");
        }

        var result = await service.ListAsync(new TaskListQuery { Page = 2, PageSize = 2 });

        Assert.Equal(new[] { "Tarefa 2", "Tarefa 1" }, result.Items.Select(task => task.Title));
        Assert.Equal(5, result.TotalCount);
        Assert.Equal(3, result.TotalPages);
    }

    [Fact]
    public async Task ListAsync_WithStatusAndPriority_ShouldCombineFilters()
    {
        var service = CreateService();
        var match = await CreateAsync(service, "Alta em andamento", TaskPriority.High);
        await service.ChangeStatusAsync(match.Id, TaskItemStatus.InProgress);
        await CreateAsync(service, "Alta pendente", TaskPriority.High);
        var lowInProgress = await CreateAsync(service, "Baixa em andamento", TaskPriority.Low);
        await service.ChangeStatusAsync(lowInProgress.Id, TaskItemStatus.InProgress);

        var result = await service.ListAsync(new TaskListQuery
        {
            Status = TaskItemStatus.InProgress,
            Priority = TaskPriority.High
        });

        Assert.Equal(match.Id, Assert.Single(result.Items).Id);
    }

    [Fact]
    public async Task ListAsync_WithSearch_ShouldMatchTitleOrDescriptionIgnoringCase()
    {
        var service = CreateService();
        var byTitle = await CreateAsync(service, "Configurar DOCKER Compose");
        var byDescription = await service.CreateAsync(new CreateTaskDto
        {
            Title = "Subir o banco",
            Description = "Usar docker no ambiente local",
            Priority = TaskPriority.Low
        });
        await CreateAsync(service, "Estudar EF Core");

        var result = await service.ListAsync(new TaskListQuery { Search = "  docker " });

        Assert.Equal(
            new[] { byTitle.Id, byDescription.Id }.Order(),
            result.Items.Select(task => task.Id).Order());
    }

    [Fact]
    public async Task ListAsync_WithOverdue_ShouldReturnOnlyOpenTasksPastDueDate()
    {
        var service = CreateService();
        var overdue = await CreateAsync(service, "Atrasada", dueDate: Now.AddDays(-1));
        await CreateAsync(service, "No prazo", dueDate: Now.AddDays(1));
        await CreateAsync(service, "Sem prazo");
        var finished = await CreateAsync(service, "Concluída atrasada", dueDate: Now.AddDays(-1));
        await service.ChangeStatusAsync(finished.Id, TaskItemStatus.Completed);

        var result = await service.ListAsync(new TaskListQuery { Overdue = true });

        Assert.Equal(overdue.Id, Assert.Single(result.Items).Id);
        Assert.True(result.Items[0].IsOverdue);
    }

    [Fact]
    public async Task ListAsync_SortedByDueDate_ShouldPutTasksWithoutDueDateLast()
    {
        var service = CreateService();
        var withoutDueDate = await CreateAsync(service, "Sem prazo");
        var later = await CreateAsync(service, "Depois", dueDate: Now.AddDays(5));
        var sooner = await CreateAsync(service, "Antes", dueDate: Now.AddDays(1));

        var result = await service.ListAsync(new TaskListQuery { Sort = TaskSort.DueDate });

        Assert.Equal(new[] { sooner.Id, later.Id, withoutDueDate.Id }, result.Items.Select(task => task.Id));
    }

    [Fact]
    public async Task GetSummaryAsync_ShouldCountActiveTasksByStatusOverdueAndArchived()
    {
        var service = CreateService();
        await CreateAsync(service, "Pendente atrasada", dueDate: Now.AddDays(-1));
        var inProgress = await CreateAsync(service, "Em andamento");
        await service.ChangeStatusAsync(inProgress.Id, TaskItemStatus.InProgress);
        var cancelled = await CreateAsync(service, "Cancelada");
        await service.ChangeStatusAsync(cancelled.Id, TaskItemStatus.Cancelled);
        var completed = await CreateAsync(service, "Concluída");
        await service.ChangeStatusAsync(completed.Id, TaskItemStatus.Completed);
        var archived = await CreateAsync(service, "Arquivada");
        await service.ChangeStatusAsync(archived.Id, TaskItemStatus.Completed);
        await service.ArchiveAsync(archived.Id);

        var summary = await service.GetSummaryAsync();

        Assert.Equal(4, summary.Total);
        Assert.Equal(1, summary.Pending);
        Assert.Equal(1, summary.InProgress);
        Assert.Equal(1, summary.Completed);
        Assert.Equal(1, summary.Cancelled);
        Assert.Equal(1, summary.Overdue);
        Assert.Equal(1, summary.Archived);
    }

    private static Task<TaskResponseDto> CreateAsync(
        TaskService service,
        string title,
        TaskPriority priority = TaskPriority.Medium,
        DateTimeOffset? dueDate = null) =>
        service.CreateAsync(new CreateTaskDto { Title = title, Priority = priority, DueDate = dueDate });

    private TaskService CreateService() => new(CreateContext(), clock);

    private TaskManagerDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<TaskManagerDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options);
}
