using TaskManager.Api.Common.Errors;
using TaskManager.Api.Models;

namespace TaskManager.UnitTests.Models;

public class TaskItemStatusTests
{
    private static readonly DateTimeOffset Now = TestTasks.Now;

    [Theory]
    [InlineData(TaskItemStatus.InProgress)]
    [InlineData(TaskItemStatus.Completed)]
    [InlineData(TaskItemStatus.Cancelled)]
    public void TransitionTo_WhenTaskIsPending_ShouldAllowNextStatus(TaskItemStatus newStatus)
    {
        var task = TestTasks.InStatus(TaskItemStatus.Pending);

        task.TransitionTo(newStatus, Now.AddMinutes(5));

        Assert.Equal(newStatus, task.Status);
        Assert.Equal(Now.AddMinutes(5), task.UpdatedAt);
    }

    [Theory]
    [InlineData(TaskItemStatus.Completed)]
    [InlineData(TaskItemStatus.Cancelled)]
    public void TransitionTo_WhenTaskIsInProgress_ShouldAllowNextStatus(TaskItemStatus newStatus)
    {
        var task = TestTasks.InStatus(TaskItemStatus.InProgress);

        task.TransitionTo(newStatus, Now.AddMinutes(5));

        Assert.Equal(newStatus, task.Status);
    }

    [Fact]
    public void Complete_WhenTaskIsCancelled_ShouldFail()
    {
        var task = TestTasks.InStatus(TaskItemStatus.Cancelled);

        Assert.Throws<BusinessRuleException>(() => task.TransitionTo(TaskItemStatus.Completed, Now.AddMinutes(5)));
        Assert.Equal(TaskItemStatus.Cancelled, task.Status);
        Assert.Null(task.CompletedAt);
    }

    [Fact]
    public void Cancel_WhenTaskIsCompleted_ShouldFail()
    {
        var task = TestTasks.InStatus(TaskItemStatus.Completed);
        var completedAt = task.CompletedAt;

        Assert.Throws<BusinessRuleException>(() => task.TransitionTo(TaskItemStatus.Cancelled, Now.AddMinutes(5)));
        Assert.Equal(TaskItemStatus.Completed, task.Status);
        Assert.Equal(completedAt, task.CompletedAt);
    }

    [Theory]
    [InlineData(TaskItemStatus.InProgress, TaskItemStatus.Pending)]
    [InlineData(TaskItemStatus.Completed, TaskItemStatus.InProgress)]
    [InlineData(TaskItemStatus.Completed, TaskItemStatus.Pending)]
    [InlineData(TaskItemStatus.Cancelled, TaskItemStatus.InProgress)]
    [InlineData(TaskItemStatus.Cancelled, TaskItemStatus.Pending)]
    public void TransitionTo_WhenTransitionIsNotInTheMvpFlow_ShouldFailAndKeepTask(
        TaskItemStatus currentStatus,
        TaskItemStatus newStatus)
    {
        var task = TestTasks.InStatus(currentStatus);
        var updatedAt = task.UpdatedAt;

        Assert.Throws<BusinessRuleException>(() => task.TransitionTo(newStatus, Now.AddMinutes(5)));
        Assert.Equal(currentStatus, task.Status);
        Assert.Equal(updatedAt, task.UpdatedAt);
    }

    [Theory]
    [InlineData(TaskItemStatus.Pending)]
    [InlineData(TaskItemStatus.InProgress)]
    [InlineData(TaskItemStatus.Completed)]
    [InlineData(TaskItemStatus.Cancelled)]
    public void TransitionTo_WhenStatusIsTheSame_ShouldFail(TaskItemStatus status)
    {
        var task = TestTasks.InStatus(status);

        Assert.Throws<BusinessRuleException>(() => task.TransitionTo(status, Now.AddMinutes(5)));
    }

    [Fact]
    public void Start_WhenTaskIsPending_ShouldKeepCompletedAtNull()
    {
        var task = TestTasks.InStatus(TaskItemStatus.Pending);

        task.TransitionTo(TaskItemStatus.InProgress, Now.AddMinutes(5));

        Assert.Null(task.CompletedAt);
    }

    [Theory]
    [InlineData(TaskItemStatus.Pending)]
    [InlineData(TaskItemStatus.InProgress)]
    public void Complete_WhenTaskIsOpen_ShouldSetCompletedAt(TaskItemStatus currentStatus)
    {
        var task = TestTasks.InStatus(currentStatus);
        var occurredAt = new DateTimeOffset(2026, 12, 1, 10, 30, 0, TimeSpan.FromHours(-3));

        task.TransitionTo(TaskItemStatus.Completed, occurredAt);

        Assert.Equal(occurredAt, task.CompletedAt);
        Assert.Equal(TimeSpan.Zero, task.CompletedAt!.Value.Offset);
    }

    [Theory]
    [InlineData(TaskItemStatus.Pending)]
    [InlineData(TaskItemStatus.InProgress)]
    public void Cancel_WhenTaskIsOpen_ShouldKeepCompletedAtNull(TaskItemStatus currentStatus)
    {
        var task = TestTasks.InStatus(currentStatus);

        task.TransitionTo(TaskItemStatus.Cancelled, Now.AddMinutes(5));

        Assert.Null(task.CompletedAt);
    }
}
