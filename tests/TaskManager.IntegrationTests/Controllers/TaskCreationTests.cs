using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Api.Models;
using TaskManager.IntegrationTests.Infrastructure;

namespace TaskManager.IntegrationTests.Controllers;

[Collection(PostgreSqlCollection.Name)]
public class TaskCreationTests
{
    private readonly TaskApiFactory factory;
    private readonly HttpClient client;

    public TaskCreationTests(TaskApiFactory factory)
    {
        this.factory = factory;
        client = factory.CreateClient();
    }

    public static TheoryData<string> InvalidTitles => new()
    {
        "AB",
        new string('a', 101),
        "",
        "   "
    };

    public static TheoryData<string> BoundaryTitles => new()
    {
        "abc",
        new string('a', 100)
    };

    [Fact]
    public async Task Create_WithValidTitle_ShouldReturnCreatedPendingTask()
    {
        var response = await client.PostAsJsonAsync(TaskApiClient.TasksPath, new
        {
            title = "Estudar C#",
            description = "Ler sobre records",
            priority = "High"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var task = await response.ReadTaskAsync();
        Assert.Equal("Estudar C#", task.Title);
        Assert.Equal("Ler sobre records", task.Description);
        Assert.Equal(TaskPriority.High, task.Priority);
        Assert.Equal(TaskItemStatus.Pending, task.Status);
        Assert.Null(task.CompletedAt);
        Assert.False(task.IsArchived);
        Assert.Equal($"{TaskApiClient.TasksPath}/{task.Id}", response.Headers.Location?.AbsolutePath);
    }

    [Fact]
    public async Task Create_WithValidTitle_ShouldPersistTaskWithoutCompletedAt()
    {
        var created = await client.CreateTaskAsync("  Estudar C#  ");

        var stored = await factory.FindStoredTaskAsync(created.Id);

        Assert.NotNull(stored);
        Assert.Equal("Estudar C#", stored.Title);
        Assert.Equal(TaskItemStatus.Pending, stored.Status);
        Assert.Null(stored.CompletedAt);
    }

    [Theory]
    [MemberData(nameof(BoundaryTitles))]
    public async Task Create_WithTitleAtLengthLimit_ShouldSucceed(string title)
    {
        var response = await client.PostAsJsonAsync(TaskApiClient.TasksPath, new { title, priority = "Low" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(title, (await response.ReadTaskAsync()).Title);
    }

    [Theory]
    [MemberData(nameof(InvalidTitles))]
    public async Task Create_WithInvalidTitle_ShouldReturnValidationProblem(string title)
    {
        var response = await client.PostAsJsonAsync(TaskApiClient.TasksPath, new { title, priority = "Low" });

        await AssertTitleValidationProblemAsync(response);
    }

    [Fact]
    public async Task Create_WithoutTitle_ShouldReturnValidationProblem()
    {
        var response = await client.PostAsJsonAsync(TaskApiClient.TasksPath, new { priority = "Low" });

        await AssertTitleValidationProblemAsync(response);
    }

    [Fact]
    public async Task Create_WithTitleShorterThanThreeCharactersAfterTrim_ShouldReturnBadRequest()
    {
        var response = await client.PostAsJsonAsync(TaskApiClient.TasksPath, new { title = "  AB  ", priority = "Low" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(400, problem.Status);
    }

    [Fact]
    public async Task Create_WithoutPriority_ShouldReturnValidationProblem()
    {
        var response = await client.PostAsJsonAsync(TaskApiClient.TasksPath, new { title = "Estudar C#" });

        var problem = await ReadValidationProblemAsync(response);
        Assert.Contains(problem.Errors.Keys, key => key.Equals("Priority", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Create_WithNumericPriority_ShouldReturnBadRequest()
    {
        var response = await client.PostAsJsonAsync(TaskApiClient.TasksPath, new { title = "Estudar C#", priority = 1 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task AssertTitleValidationProblemAsync(HttpResponseMessage response)
    {
        var problem = await ReadValidationProblemAsync(response);
        Assert.Contains(problem.Errors.Keys, key => key.Equals("Title", StringComparison.OrdinalIgnoreCase));
    }

    private static async Task<ValidationProblemDetails> ReadValidationProblemAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        return problem;
    }
}
