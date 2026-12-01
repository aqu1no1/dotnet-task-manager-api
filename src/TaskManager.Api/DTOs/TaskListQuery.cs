using System.ComponentModel.DataAnnotations;
using TaskManager.Api.Models;

namespace TaskManager.Api.DTOs;

public class TaskListQuery
{
    public const int MaxPageSize = 100;

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, MaxPageSize)]
    public int PageSize { get; set; } = 20;

    [EnumDataType(typeof(TaskItemStatus))]
    public TaskItemStatus? Status { get; set; }

    [EnumDataType(typeof(TaskPriority))]
    public TaskPriority? Priority { get; set; }

    [StringLength(100)]
    public string? Search { get; set; }

    public bool Overdue { get; set; }

    public bool Archived { get; set; }

    [EnumDataType(typeof(TaskSort))]
    public TaskSort Sort { get; set; } = TaskSort.Newest;
}
