using System.Net;
using System.Net.Http.Json;
using TaskManager.Api.DTOs;
using TaskManager.Api.Models;
using TaskManager.IntegrationTests.Infrastructure;

namespace TaskManager.IntegrationTests.Controllers;

[Collection(PostgreSqlCollection.Name)]
public class TaskListTests(TaskApiFactory factory)
{
    private readonly HttpClient client = factory.CreateClient();

    [Fact]
    public async Task List_WithPageAndSearch_ShouldReturnPageAndTotals()
    {
        var term = NewTerm();
        for (var index = 0; index < 3; index++)
        {
            await client.CreateTaskAsync($"Paginar {term} {index}");
        }

        var page = await ListAsync($"search={term}&page=2&pageSize=2");

        Assert.Single(page.Items);
        Assert.Equal(2, page.Page);
        Assert.Equal(2, page.PageSize);
        Assert.Equal(3, page.TotalCount);
        Assert.Equal(2, page.TotalPages);
    }

    [Fact]
    public async Task List_WithSearch_ShouldIgnoreCase()
    {
        var term = NewTerm();
        var created = await client.CreateTaskAsync($"Buscar {term.ToUpperInvariant()}");

        var page = await ListAsync($"search={term.ToLowerInvariant()}");

        Assert.Equal(created.Id, Assert.Single(page.Items).Id);
    }

    [Fact]
    public async Task List_WithStatusAndPriority_ShouldCombineFilters()
    {
        var term = NewTerm();
        var match = await CreateAsync($"Filtrar {term} alta", "High");
        (await client.ChangeStatusAsync(match.Id, TaskItemStatus.InProgress)).EnsureSuccessStatusCode();
        await CreateAsync($"Filtrar {term} alta pendente", "High");
        var low = await CreateAsync($"Filtrar {term} baixa", "Low");
        (await client.ChangeStatusAsync(low.Id, TaskItemStatus.InProgress)).EnsureSuccessStatusCode();

        var page = await ListAsync($"search={term}&status=InProgress&priority=High");

        Assert.Equal(match.Id, Assert.Single(page.Items).Id);
    }

    [Fact]
    public async Task List_WithOverdue_ShouldReturnOnlyOpenTasksPastDueDate()
    {
        var term = NewTerm();
        var overdue = await CreateAsync($"Atrasada {term}", "Medium", DateTimeOffset.UtcNow.AddDays(-1));
        await CreateAsync($"No prazo {term}", "Medium", DateTimeOffset.UtcNow.AddDays(1));

        var page = await ListAsync($"search={term}&overdue=true");

        var task = Assert.Single(page.Items);
        Assert.Equal(overdue.Id, task.Id);
        Assert.True(task.IsOverdue);
    }

    [Fact]
    public async Task List_SortedByDueDate_ShouldReturnSoonestFirst()
    {
        var term = NewTerm();
        var later = await CreateAsync($"Depois {term}", "Medium", DateTimeOffset.UtcNow.AddDays(5));
        var sooner = await CreateAsync($"Antes {term}", "Medium", DateTimeOffset.UtcNow.AddDays(1));

        var page = await ListAsync($"search={term}&sort=DueDate");

        Assert.Equal(new[] { sooner.Id, later.Id }, page.Items.Select(task => task.Id));
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=101")]
    [InlineData("status=Reopened")]
    [InlineData("status=99")]
    [InlineData("sort=Title")]
    public async Task List_WithInvalidQuery_ShouldReturnBadRequest(string query)
    {
        var response = await client.GetAsync($"{TaskApiClient.TasksPath}?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Summary_AfterCreatingTasks_ShouldCountThem()
    {
        var before = await GetSummaryAsync();
        await client.CreateTaskAsync($"Resumo {NewTerm()}");
        var overdue = await CreateAsync($"Resumo atrasada {NewTerm()}", "Low", DateTimeOffset.UtcNow.AddDays(-1));
        (await client.ChangeStatusAsync(overdue.Id, TaskItemStatus.InProgress)).EnsureSuccessStatusCode();

        var after = await GetSummaryAsync();

        Assert.Equal(before.Total + 2, after.Total);
        Assert.Equal(before.Pending + 1, after.Pending);
        Assert.Equal(before.InProgress + 1, after.InProgress);
        Assert.Equal(before.Overdue + 1, after.Overdue);
        Assert.Equal(before.Archived, after.Archived);
    }

    private static string NewTerm() => Guid.NewGuid().ToString("N")[..12];

    private async Task<TaskResponseDto> CreateAsync(string title, string priority, DateTimeOffset? dueDate = null)
    {
        var response = await client.PostAsJsonAsync(TaskApiClient.TasksPath, new { title, priority, dueDate });
        response.EnsureSuccessStatusCode();
        return await response.ReadTaskAsync();
    }

    private async Task<PagedResponseDto<TaskResponseDto>> ListAsync(string query)
    {
        var page = await client.GetFromJsonAsync<PagedResponseDto<TaskResponseDto>>(
            $"{TaskApiClient.TasksPath}?{query}",
            TaskApiClient.JsonOptions);
        return page ?? throw new InvalidOperationException("The response body is empty.");
    }

    private async Task<TaskSummaryDto> GetSummaryAsync()
    {
        var summary = await client.GetFromJsonAsync<TaskSummaryDto>(
            $"{TaskApiClient.TasksPath}/summary",
            TaskApiClient.JsonOptions);
        return summary ?? throw new InvalidOperationException("The response body is empty.");
    }
}
