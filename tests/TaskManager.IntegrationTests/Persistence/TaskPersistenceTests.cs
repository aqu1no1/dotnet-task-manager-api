using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskManager.Api.Data;
using TaskManager.Api.Models;
using TaskManager.IntegrationTests.Infrastructure;

namespace TaskManager.IntegrationTests.Persistence;

[Collection(PostgreSqlCollection.Name)]
public class TaskPersistenceTests(TaskApiFactory factory)
{
    [Fact]
    public async Task SaveChanges_WithNewTask_ShouldReadItBackFromPostgreSql()
    {
        var dueDate = new DateTimeOffset(2026, 12, 15, 18, 0, 0, TimeSpan.FromHours(-3));
        var task = new TaskItem("Persist integration test", TaskPriority.High, DateTimeOffset.UtcNow, "Descrição", dueDate);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<TaskManagerDbContext>();
            dbContext.TaskItems.Add(task);
            await dbContext.SaveChangesAsync();
        }

        var stored = await factory.FindStoredTaskAsync(task.Id);

        Assert.NotNull(stored);
        Assert.Equal(task.Title, stored.Title);
        Assert.Equal("Descrição", stored.Description);
        Assert.Equal(TaskItemStatus.Pending, stored.Status);
        Assert.Equal(TaskPriority.High, stored.Priority);
        Assert.Equal(dueDate, stored.DueDate);
        Assert.Null(stored.CompletedAt);
        Assert.False(stored.IsArchived);
    }
}
