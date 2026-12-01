using System.Net;
using TaskManager.Api.Models;
using TaskManager.IntegrationTests.Infrastructure;

namespace TaskManager.IntegrationTests.Controllers;

[Collection(PostgreSqlCollection.Name)]
public class TaskDeleteTests
{
    private readonly TaskApiFactory factory;
    private readonly HttpClient client;

    public TaskDeleteTests(TaskApiFactory factory)
    {
        this.factory = factory;
        client = factory.CreateClient();
    }

    [Theory]
    [InlineData(TaskItemStatus.Pending)]
    [InlineData(TaskItemStatus.InProgress)]
    [InlineData(TaskItemStatus.Completed)]
    [InlineData(TaskItemStatus.Cancelled)]
    public async Task Delete_WhenTaskIsNotArchived_ShouldRemoveIt(TaskItemStatus status)
    {
        var created = await client.CreateTaskAsync("Excluir tarefa");
        if (status != TaskItemStatus.Pending)
        {
            (await client.ChangeStatusAsync(created.Id, status)).EnsureSuccessStatusCode();
        }

        var response = await client.DeleteAsync($"{TaskApiClient.TasksPath}/{created.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Null(await factory.FindStoredTaskAsync(created.Id));
        var lookup = await client.GetAsync($"{TaskApiClient.TasksPath}/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, lookup.StatusCode);
    }

    [Fact]
    public async Task Delete_WhenTaskIsArchived_ShouldReturnConflictAndKeepIt()
    {
        var created = await client.CreateTaskAsync("Excluir arquivada");
        (await client.ChangeStatusAsync(created.Id, TaskItemStatus.Completed)).EnsureSuccessStatusCode();
        (await client.PostAsync($"{TaskApiClient.TasksPath}/{created.Id}/archive", null)).EnsureSuccessStatusCode();

        var response = await client.DeleteAsync($"{TaskApiClient.TasksPath}/{created.Id}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.NotNull(await factory.FindStoredTaskAsync(created.Id));
    }

    [Fact]
    public async Task Delete_WhenTaskDoesNotExist_ShouldReturnNotFound()
    {
        var response = await client.DeleteAsync($"{TaskApiClient.TasksPath}/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
