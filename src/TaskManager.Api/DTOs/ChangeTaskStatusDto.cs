using System.ComponentModel.DataAnnotations;
using TaskManager.Api.Models;

namespace TaskManager.Api.DTOs;

public class ChangeTaskStatusDto
{
    [Required]
    public TaskItemStatus? Status { get; set; }
}
