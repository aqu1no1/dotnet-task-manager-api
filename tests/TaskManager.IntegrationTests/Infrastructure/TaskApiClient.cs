using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskManager.Api.DTOs;
using TaskManager.Api.Models;

namespace TaskManager.IntegrationTests.Infrastructure;

internal static class TaskApiClient
{
    public const string TasksPath = "/api/tasks";

    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task<TaskResponseDto> CreateTaskAsync(this HttpClient client, string title = "Estudar C#")
    {
        var response = await client.PostAsJsonAsync(TasksPath, new { title, priority = "Medium" });
        response.EnsureSuccessStatusCode();
        return await response.ReadTaskAsync();
    }

    public static Task<HttpResponseMessage> ChangeStatusAsync(this HttpClient client, Guid id, TaskItemStatus status) =>
        client.PatchAsJsonAsync($"{TasksPath}/{id}/status", new { status = status.ToString() });

    public static async Task<TaskResponseDto> ReadTaskAsync(this HttpResponseMessage response)
    {
        var task = await response.Content.ReadFromJsonAsync<TaskResponseDto>(JsonOptions);
        return task ?? throw new InvalidOperationException("The response body is empty.");
    }
}
