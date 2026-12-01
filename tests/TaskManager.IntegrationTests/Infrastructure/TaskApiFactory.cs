using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskManager.Api.Data;
using TaskManager.Api.Models;

namespace TaskManager.IntegrationTests.Infrastructure;

public sealed class TaskApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")))
        {
            throw new InvalidOperationException("Set ConnectionStrings__DefaultConnection to a dedicated test database.");
        }

        await using var scope = Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TaskManagerDbContext>();
        await dbContext.Database.EnsureCreatedAsync();
    }

    public async Task<TaskItem?> FindStoredTaskAsync(Guid id)
    {
        await using var scope = Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TaskManagerDbContext>();
        return await dbContext.TaskItems.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id);
    }

    Task IAsyncLifetime.DisposeAsync() => base.DisposeAsync().AsTask();
}
