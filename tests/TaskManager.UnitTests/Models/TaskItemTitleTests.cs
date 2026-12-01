using TaskManager.Api.Models;

namespace TaskManager.UnitTests.Models;

public class TaskItemTitleTests
{
    private static readonly DateTimeOffset Now = TestTasks.Now;

    public static TheoryData<string> InvalidTitles => new()
    {
        "AB",
        new string('a', 101),
        "",
        "   ",
        "  AB  "
    };

    public static TheoryData<string> BoundaryTitles => new()
    {
        "abc",
        new string('a', 100)
    };

    [Theory]
    [MemberData(nameof(BoundaryTitles))]
    public void Create_WithTitleAtLengthLimit_ShouldSucceed(string title)
    {
        var task = new TaskItem(title, TaskPriority.Medium, Now);

        Assert.Equal(title, task.Title);
    }

    [Theory]
    [MemberData(nameof(InvalidTitles))]
    public void Create_WithInvalidTitle_ShouldFail(string title)
    {
        var exception = Assert.Throws<ArgumentException>(() => new TaskItem(title, TaskPriority.Medium, Now));

        Assert.Equal("title", exception.ParamName);
    }

    [Fact]
    public void Create_WithoutTitle_ShouldFail()
    {
        Assert.Throws<ArgumentException>(() => new TaskItem(null!, TaskPriority.Medium, Now));
    }

    [Fact]
    public void Create_WithSurroundingSpaces_ShouldTrimBeforeCheckingLength()
    {
        var task = new TaskItem($"  {new string('a', 100)}  ", TaskPriority.Medium, Now);

        Assert.Equal(new string('a', 100), task.Title);
    }

    [Theory]
    [MemberData(nameof(InvalidTitles))]
    public void UpdateDetails_WithInvalidTitle_ShouldFailAndKeepTask(string title)
    {
        var task = TestTasks.InStatus(TaskItemStatus.Pending);

        Assert.Throws<ArgumentException>(() => task.UpdateDetails(title, TaskPriority.High, Now.AddMinutes(5)));
        Assert.Equal("Estudar C#", task.Title);
        Assert.Equal(TaskPriority.Medium, task.Priority);
        Assert.Equal(Now, task.UpdatedAt);
    }
}
