using TaskManager.Api.Common.Errors;
using TaskManager.Api.Models;

namespace TaskManager.UnitTests.Models;

public class TaskItemUpdateDetailsTests
{
    private static readonly DateTimeOffset Now = TestTasks.Now;

    [Theory]
    [InlineData(TaskItemStatus.Pending)]
    [InlineData(TaskItemStatus.InProgress)]
    public void UpdateDetails_WhenTaskIsOpen_ShouldReplaceDetails(TaskItemStatus status)
    {
        var task = TestTasks.InStatus(status);
        var dueDate = new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.FromHours(-3));

        task.UpdateDetails("  Estudar EF Core  ", TaskPriority.High, Now.AddMinutes(5), "Migrations", dueDate);

        Assert.Equal("Estudar EF Core", task.Title);
        Assert.Equal("Migrations", task.Description);
        Assert.Equal(TaskPriority.High, task.Priority);
        Assert.Equal(dueDate, task.DueDate);
        Assert.Equal(TimeSpan.Zero, task.DueDate!.Value.Offset);
        Assert.Equal(Now.AddMinutes(5), task.UpdatedAt);
        Assert.Equal(status, task.Status);
    }

    [Fact]
    public void UpdateDetails_WithoutOptionalFields_ShouldClearThem()
    {
        var task = new TaskItem("Estudar C#", TaskPriority.Low, Now, "Descrição", Now.AddDays(1));

        task.UpdateDetails("Estudar C#", TaskPriority.Low, Now.AddMinutes(5));

        Assert.Null(task.Description);
        Assert.Null(task.DueDate);
    }

    [Theory]
    [InlineData(TaskItemStatus.Completed)]
    [InlineData(TaskItemStatus.Cancelled)]
    public void UpdateDetails_WhenTaskIsFinished_ShouldFail(TaskItemStatus status)
    {
        var task = TestTasks.InStatus(status);

        Assert.Throws<BusinessRuleException>(() =>
            task.UpdateDetails("Novo título", TaskPriority.High, Now.AddMinutes(5)));
        Assert.Equal("Estudar C#", task.Title);
    }

    [Fact]
    public void UpdateDetails_WithDescriptionLongerThanLimit_ShouldFailAndKeepTask()
    {
        var task = TestTasks.InStatus(TaskItemStatus.Pending);

        Assert.Throws<ArgumentException>(() =>
            task.UpdateDetails("Novo título", TaskPriority.High, Now.AddMinutes(5), new string('a', 2001)));
        Assert.Equal("Estudar C#", task.Title);
        Assert.Equal(TaskPriority.Medium, task.Priority);
    }

    [Fact]
    public void UpdateDetails_WithUndefinedPriority_ShouldFailAndKeepTask()
    {
        var task = TestTasks.InStatus(TaskItemStatus.Pending);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            task.UpdateDetails("Novo título", (TaskPriority)99, Now.AddMinutes(5)));
        Assert.Equal("Estudar C#", task.Title);
        Assert.Equal(TaskPriority.Medium, task.Priority);
    }
}
