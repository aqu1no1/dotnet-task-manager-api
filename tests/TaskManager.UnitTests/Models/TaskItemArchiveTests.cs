using TaskManager.Api.Common.Errors;
using TaskManager.Api.Models;

namespace TaskManager.UnitTests.Models;

public class TaskItemArchiveTests
{
    private static readonly DateTimeOffset Now = TestTasks.Now;

    [Fact]
    public void Archive_WhenTaskIsCompleted_ShouldSucceed()
    {
        var task = TestTasks.InStatus(TaskItemStatus.Completed);

        task.Archive(Now.AddMinutes(5));

        Assert.True(task.IsArchived);
        Assert.Equal(TaskItemStatus.Completed, task.Status);
        Assert.Equal(Now.AddMinutes(5), task.UpdatedAt);
    }

    [Theory]
    [InlineData(TaskItemStatus.Pending)]
    [InlineData(TaskItemStatus.InProgress)]
    [InlineData(TaskItemStatus.Cancelled)]
    public void Archive_WhenTaskIsNotCompleted_ShouldFail(TaskItemStatus status)
    {
        var task = TestTasks.InStatus(status);

        Assert.Throws<BusinessRuleException>(() => task.Archive(Now.AddMinutes(5)));
        Assert.False(task.IsArchived);
    }

    [Fact]
    public void Archive_WhenTaskIsAlreadyArchived_ShouldFail()
    {
        var task = TestTasks.Archived();
        var updatedAt = task.UpdatedAt;

        Assert.Throws<BusinessRuleException>(() => task.Archive(Now.AddMinutes(5)));
        Assert.Equal(updatedAt, task.UpdatedAt);
    }

    [Fact]
    public void Update_WhenTaskIsArchived_ShouldFail()
    {
        var task = TestTasks.Archived();

        Assert.Throws<BusinessRuleException>(() =>
            task.UpdateDetails("Novo título", TaskPriority.High, Now.AddMinutes(5)));
        Assert.Equal("Estudar C#", task.Title);
    }

    [Theory]
    [InlineData(TaskItemStatus.Pending)]
    [InlineData(TaskItemStatus.InProgress)]
    [InlineData(TaskItemStatus.Completed)]
    [InlineData(TaskItemStatus.Cancelled)]
    public void TransitionTo_WhenTaskIsArchived_ShouldFail(TaskItemStatus newStatus)
    {
        var task = TestTasks.Archived();

        Assert.Throws<BusinessRuleException>(() => task.TransitionTo(newStatus, Now.AddMinutes(5)));
        Assert.Equal(TaskItemStatus.Completed, task.Status);
        Assert.True(task.IsArchived);
    }

    [Fact]
    public void Unarchive_WhenTaskIsArchived_ShouldSucceed()
    {
        var task = TestTasks.Archived();

        task.Unarchive(Now.AddMinutes(5));

        Assert.False(task.IsArchived);
        Assert.Equal(TaskItemStatus.Completed, task.Status);
        Assert.Equal(Now.AddMinutes(5), task.UpdatedAt);
    }

    [Fact]
    public void EnsureCanBeDeleted_WhenTaskIsArchived_ShouldFail()
    {
        var task = TestTasks.Archived();

        Assert.Throws<BusinessRuleException>(task.EnsureCanBeDeleted);
    }

    [Theory]
    [InlineData(TaskItemStatus.Pending)]
    [InlineData(TaskItemStatus.InProgress)]
    [InlineData(TaskItemStatus.Completed)]
    [InlineData(TaskItemStatus.Cancelled)]
    public void EnsureCanBeDeleted_WhenTaskIsNotArchived_ShouldSucceed(TaskItemStatus status)
    {
        var task = TestTasks.InStatus(status);

        var exception = Record.Exception(task.EnsureCanBeDeleted);

        Assert.Null(exception);
    }

    [Fact]
    public void Unarchive_WhenTaskIsNotArchived_ShouldFail()
    {
        var task = TestTasks.InStatus(TaskItemStatus.Completed);

        Assert.Throws<BusinessRuleException>(() => task.Unarchive(Now.AddMinutes(5)));
    }
}
