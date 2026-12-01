using System.Net;
using System.Net.Http.Json;
using TaskManager.Api.DTOs;
using TaskManager.Api.Models;
using TaskManager.IntegrationTests.Infrastructure;

namespace TaskManager.IntegrationTests.Controllers;

[Collection(PostgreSqlCollection.Name)]
public class TaskArchiveTests
{
    private readonly TaskApiFactory factory;
    private readonly HttpClient client;

    public TaskArchiveTests(TaskApiFactory factory)
    {
        this.factory = factory;
        client = factory.CreateClient();
    }

    [Fact]
    public async Task Archive_WhenTaskIsCompleted_ShouldPersistArchivedState()
    {
        var created = await CreateCompletedTaskAsync("Arquivar concluída");

        var response = await client.PostAsync($"{TaskApiClient.TasksPath}/{created.Id}/archive", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True((await response.ReadTaskAsync()).IsArchived);
        var task = await (await client.GetAsync($"{TaskApiClient.TasksPath}/{created.Id}")).ReadTaskAsync();
        Assert.True(task.IsArchived);
        Assert.Equal(TaskItemStatus.Completed, task.Status);

        var stored = await factory.FindStoredTaskAsync(created.Id);
        Assert.NotNull(stored);
        Assert.True(stored.IsArchived);
    }

    [Fact]
    public async Task Archive_WhenTaskIsNotCompleted_ShouldReturnConflict()
    {
        var created = await client.CreateTaskAsync("Arquivar pendente");

        var response = await client.PostAsync($"{TaskApiClient.TasksPath}/{created.Id}/archive", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var stored = await factory.FindStoredTaskAsync(created.Id);
        Assert.NotNull(stored);
        Assert.False(stored.IsArchived);
    }

    [Fact]
    public async Task List_ShouldSeparateActiveAndArchivedTasks()
    {
        var title = $"Listar arquivada {Guid.NewGuid():N}";
        var archived = await CreateArchivedTaskAsync(title);

        var active = await ListAsync(title, archived: false);
        var archivedOnly = await ListAsync(title, archived: true);

        Assert.DoesNotContain(active.Items, task => task.Id == archived.Id);
        Assert.Equal(archived.Id, Assert.Single(archivedOnly.Items).Id);
    }

    [Fact]
    public async Task Update_WhenTaskIsArchived_ShouldReturnConflict()
    {
        var archived = await CreateArchivedTaskAsync("Editar arquivada");

        var response = await client.PutAsJsonAsync(
            $"{TaskApiClient.TasksPath}/{archived.Id}",
            new { title = "Novo título", priority = "Low" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var stored = await factory.FindStoredTaskAsync(archived.Id);
        Assert.NotNull(stored);
        Assert.Equal("Editar arquivada", stored.Title);
    }

    [Fact]
    public async Task ChangeStatus_WhenTaskIsArchived_ShouldReturnConflict()
    {
        var archived = await CreateArchivedTaskAsync("Status de arquivada");

        var response = await client.ChangeStatusAsync(archived.Id, TaskItemStatus.Cancelled);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Unarchive_WhenTaskIsArchived_ShouldPersistUnarchivedState()
    {
        var archived = await CreateArchivedTaskAsync("Desarquivar tarefa");

        var response = await client.PostAsync($"{TaskApiClient.TasksPath}/{archived.Id}/unarchive", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var stored = await factory.FindStoredTaskAsync(archived.Id);
        Assert.NotNull(stored);
        Assert.False(stored.IsArchived);
        Assert.Equal(TaskItemStatus.Completed, stored.Status);
    }

    [Fact]
    public async Task Archive_WhenTaskDoesNotExist_ShouldReturnNotFound()
    {
        var response = await client.PostAsync($"{TaskApiClient.TasksPath}/{Guid.NewGuid()}/archive", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<TaskResponseDto> CreateCompletedTaskAsync(string title)
    {
        var created = await client.CreateTaskAsync(title);
        var response = await client.ChangeStatusAsync(created.Id, TaskItemStatus.Completed);
        response.EnsureSuccessStatusCode();
        return created;
    }

    private async Task<TaskResponseDto> CreateArchivedTaskAsync(string title)
    {
        var created = await CreateCompletedTaskAsync(title);
        var response = await client.PostAsync($"{TaskApiClient.TasksPath}/{created.Id}/archive", null);
        response.EnsureSuccessStatusCode();
        return created;
    }

    private async Task<PagedResponseDto<TaskResponseDto>> ListAsync(string search, bool archived)
    {
        var page = await client.GetFromJsonAsync<PagedResponseDto<TaskResponseDto>>(
            $"{TaskApiClient.TasksPath}?search={Uri.EscapeDataString(search)}&archived={archived}",
            TaskApiClient.JsonOptions);
        return page ?? throw new InvalidOperationException("The response body is empty.");
    }
}
