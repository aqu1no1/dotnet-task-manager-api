using TaskManager.Api.Models;

namespace TaskManager.UnitTests.Models;

internal static class TestTasks
{
    public static readonly DateTimeOffset Now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    public static TaskItem InStatus(TaskItemStatus status)
    {
        var task = new TaskItem("Estudar C#", TaskPriority.Medium, Now);

        if (status != TaskItemStatus.Pending)
        {
            task.TransitionTo(status, Now.AddMinutes(1));
        }

        return task;
    }

    public static TaskItem Archived()
    {
        var task = InStatus(TaskItemStatus.Completed);
        task.Archive(Now.AddMinutes(2));
        return task;
    }
}
