using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Api.Models;
using TaskManager.IntegrationTests.Infrastructure;

namespace TaskManager.IntegrationTests.Controllers;

[Collection(PostgreSqlCollection.Name)]
public class TaskStatusTests
{
    private static readonly TimeSpan DatabasePrecision = TimeSpan.FromMilliseconds(1);

    private readonly TaskApiFactory factory;
    private readonly HttpClient client;

    public TaskStatusTests(TaskApiFactory factory)
    {
        this.factory = factory;
        client = factory.CreateClient();
    }

    [Fact]
    public async Task ChangeStatus_ToCompleted_ShouldPersistCompletedAt()
    {
        var created = await client.CreateTaskAsync("Concluir tarefa");
        var before = DateTimeOffset.UtcNow;

        var response = await client.ChangeStatusAsync(created.Id, TaskItemStatus.Completed);

        var after = DateTimeOffset.UtcNow;
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var task = await response.ReadTaskAsync();
        Assert.Equal(TaskItemStatus.Completed, task.Status);
        Assert.NotNull(task.CompletedAt);
        Assert.InRange(task.CompletedAt.GetValueOrDefault(), before, after);

        var stored = await factory.FindStoredTaskAsync(created.Id);
        Assert.NotNull(stored);
        Assert.Equal(TaskItemStatus.Completed, stored.Status);
        Assert.NotNull(stored.CompletedAt);
        Assert.InRange(stored.CompletedAt.GetValueOrDefault(), before - DatabasePrecision, after + DatabasePrecision);
    }

    [Fact]
    public async Task ChangeStatus_ToInProgress_ShouldKeepCompletedAtNull()
    {
        var created = await client.CreateTaskAsync("Iniciar tarefa");

        var response = await client.ChangeStatusAsync(created.Id, TaskItemStatus.InProgress);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var stored = await factory.FindStoredTaskAsync(created.Id);
        Assert.NotNull(stored);
        Assert.Equal(TaskItemStatus.InProgress, stored.Status);
        Assert.Null(stored.CompletedAt);
    }

    [Fact]
    public async Task ChangeStatus_WhenTransitionIsNotAllowed_ShouldReturnConflictAndKeepTask()
    {
        var created = await client.CreateTaskAsync("Cancelar concluída");
        await client.ChangeStatusAsync(created.Id, TaskItemStatus.Completed);

        var response = await client.ChangeStatusAsync(created.Id, TaskItemStatus.Cancelled);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(409, problem.Status);
        Assert.Contains("Completed", problem.Detail);

        var task = await (await client.GetAsync($"{TaskApiClient.TasksPath}/{created.Id}")).ReadTaskAsync();
        Assert.Equal(TaskItemStatus.Completed, task.Status);
    }

    [Fact]
    public async Task ChangeStatus_WhenTaskIsCancelled_ShouldNotComplete()
    {
        var created = await client.CreateTaskAsync("Concluir cancelada");
        await client.ChangeStatusAsync(created.Id, TaskItemStatus.Cancelled);

        var response = await client.ChangeStatusAsync(created.Id, TaskItemStatus.Completed);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var stored = await factory.FindStoredTaskAsync(created.Id);
        Assert.NotNull(stored);
        Assert.Equal(TaskItemStatus.Cancelled, stored.Status);
        Assert.Null(stored.CompletedAt);
    }

    [Fact]
    public async Task ChangeStatus_WithUnknownStatus_ShouldReturnBadRequest()
    {
        var created = await client.CreateTaskAsync("Status inválido");

        var response = await client.PatchAsJsonAsync(
            $"{TaskApiClient.TasksPath}/{created.Id}/status",
            new { status = "Reopened" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ChangeStatus_WhenTaskDoesNotExist_ShouldReturnNotFound()
    {
        var response = await client.ChangeStatusAsync(Guid.NewGuid(), TaskItemStatus.InProgress);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
