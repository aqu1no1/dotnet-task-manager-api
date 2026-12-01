using TaskManager.Api.Models;

namespace TaskManager.UnitTests.Models;

public class TaskItemTests
{
    private static readonly DateTimeOffset Now = TestTasks.Now;

    [Fact]
    public void Create_WithValidTitle_ShouldStartPending()
    {
        var task = new TaskItem("Estudar C#", TaskPriority.High, Now, "Ler a documentação", Now.AddDays(1));

        Assert.NotEqual(Guid.Empty, task.Id);
        Assert.Equal("Estudar C#", task.Title);
        Assert.Equal("Ler a documentação", task.Description);
        Assert.Equal(TaskPriority.High, task.Priority);
        Assert.Equal(TaskItemStatus.Pending, task.Status);
        Assert.Equal(Now.AddDays(1), task.DueDate);
        Assert.Null(task.CompletedAt);
        Assert.False(task.IsArchived);
        Assert.Equal(Now, task.CreatedAt);
        Assert.Equal(Now, task.UpdatedAt);
    }

    [Fact]
    public void Create_WithDescriptionLongerThanLimit_ShouldFail()
    {
        Assert.Throws<ArgumentException>(() =>
            new TaskItem("Estudar C#", TaskPriority.Low, Now, new string('a', 2001)));
    }

    [Fact]
    public void Create_WithUndefinedPriority_ShouldFail()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new TaskItem("Estudar C#", (TaskPriority)99, Now));
    }

    [Fact]
    public void IsOverdue_WhenOpenTaskIsPastDueDate_ShouldBeTrue()
    {
        var task = new TaskItem("Revisar release", TaskPriority.Low, Now, dueDate: Now.AddMinutes(-1));

        Assert.True(task.IsOverdue(Now));
    }

    [Theory]
    [InlineData(TaskItemStatus.Completed)]
    [InlineData(TaskItemStatus.Cancelled)]
    public void IsOverdue_WhenTaskIsFinished_ShouldBeFalse(TaskItemStatus status)
    {
        var task = new TaskItem("Revisar release", TaskPriority.Low, Now, dueDate: Now.AddMinutes(-1));

        task.TransitionTo(status, Now);

        Assert.False(task.IsOverdue(Now));
    }

    [Fact]
    public void IsOverdue_WithoutDueDate_ShouldBeFalse()
    {
        var task = new TaskItem("Revisar release", TaskPriority.Low, Now);

        Assert.False(task.IsOverdue(Now.AddYears(1)));
    }
}
