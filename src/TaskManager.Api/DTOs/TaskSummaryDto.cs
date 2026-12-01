namespace TaskManager.Api.DTOs;

public class TaskSummaryDto
{
    public int Total { get; init; }

    public int Pending { get; init; }

    public int InProgress { get; init; }

    public int Completed { get; init; }

    public int Cancelled { get; init; }

    public int Overdue { get; init; }

    public int Archived { get; init; }
}
