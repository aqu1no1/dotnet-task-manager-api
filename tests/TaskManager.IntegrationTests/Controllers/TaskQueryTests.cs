using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Api.Models;
using TaskManager.IntegrationTests.Infrastructure;

namespace TaskManager.IntegrationTests.Controllers;

[Collection(PostgreSqlCollection.Name)]
public class TaskQueryTests
{
    private readonly TaskApiFactory factory;
    private readonly HttpClient client;

    public TaskQueryTests(TaskApiFactory factory)
    {
        this.factory = factory;
        client = factory.CreateClient();
    }

    [Fact]
    public async Task GetById_WhenTaskExists_ShouldReturnTask()
    {
        var created = await client.CreateTaskAsync("Consultar tarefa");

        var response = await client.GetAsync($"{TaskApiClient.TasksPath}/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var task = await response.ReadTaskAsync();
        Assert.Equal(created.Id, task.Id);
        Assert.Equal("Consultar tarefa", task.Title);
        Assert.Equal(TaskPriority.Medium, task.Priority);
        Assert.Equal(TaskItemStatus.Pending, task.Status);
        Assert.Null(task.CompletedAt);
        Assert.False(task.IsArchived);
        Assert.False(task.IsOverdue);
    }

    [Fact]
    public async Task GetById_WhenTaskDoesNotExist_ShouldReturnNotFound()
    {
        var response = await client.GetAsync($"{TaskApiClient.TasksPath}/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(404, problem.Status);
    }

    [Fact]
    public async Task Update_WhenTaskIsOpen_ShouldPersistNewDetails()
    {
        var created = await client.CreateTaskAsync("Editar tarefa");
        var dueDate = new DateTimeOffset(2026, 12, 20, 18, 0, 0, TimeSpan.FromHours(-3));

        var response = await client.PutAsJsonAsync($"{TaskApiClient.TasksPath}/{created.Id}", new
        {
            title = "Tarefa editada",
            description = "Nova descrição",
            priority = "High",
            dueDate
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var task = await (await client.GetAsync($"{TaskApiClient.TasksPath}/{created.Id}")).ReadTaskAsync();
        Assert.Equal("Tarefa editada", task.Title);
        Assert.Equal("Nova descrição", task.Description);
        Assert.Equal(TaskPriority.High, task.Priority);
        Assert.Equal(dueDate, task.DueDate);
        Assert.True(task.UpdatedAt >= created.UpdatedAt);

        var stored = await factory.FindStoredTaskAsync(created.Id);
        Assert.NotNull(stored);
        Assert.Equal("Tarefa editada", stored.Title);
        Assert.Equal(TaskPriority.High, stored.Priority);
    }

    [Fact]
    public async Task Update_WhenTaskDoesNotExist_ShouldReturnNotFound()
    {
        var response = await client.PutAsJsonAsync(
            $"{TaskApiClient.TasksPath}/{Guid.NewGuid()}",
            new { title = "Tarefa editada", priority = "Low" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_WithInvalidTitle_ShouldReturnBadRequestAndKeepTask()
    {
        var created = await client.CreateTaskAsync("Editar tarefa");

        var response = await client.PutAsJsonAsync(
            $"{TaskApiClient.TasksPath}/{created.Id}",
            new { title = "AB", priority = "Low" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var stored = await factory.FindStoredTaskAsync(created.Id);
        Assert.NotNull(stored);
        Assert.Equal("Editar tarefa", stored.Title);
    }
}
