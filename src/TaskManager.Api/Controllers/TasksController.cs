using Microsoft.AspNetCore.Mvc;
using TaskManager.Api.DTOs;
using TaskManager.Api.Services;

namespace TaskManager.Api.Controllers;

[ApiController]
[Route("api/tasks")]
public class TasksController(TaskService taskService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResponseDto<TaskResponseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponseDto<TaskResponseDto>>> List(
        [FromQuery] TaskListQuery query,
        CancellationToken cancellationToken)
    {
        return Ok(await taskService.ListAsync(query, cancellationToken));
    }

    [HttpGet("summary")]
    [ProducesResponseType<TaskSummaryDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TaskSummaryDto>> Summary(CancellationToken cancellationToken)
    {
        return Ok(await taskService.GetSummaryAsync(cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<TaskResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskResponseDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        return ToResult(await taskService.GetByIdAsync(id, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType<TaskResponseDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TaskResponseDto>> Create(CreateTaskDto dto, CancellationToken cancellationToken)
    {
        var task = await taskService.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = task.Id }, task);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<TaskResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TaskResponseDto>> Update(
        Guid id,
        UpdateTaskDto dto,
        CancellationToken cancellationToken)
    {
        return ToResult(await taskService.UpdateAsync(id, dto, cancellationToken));
    }

    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType<TaskResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TaskResponseDto>> ChangeStatus(
        Guid id,
        ChangeTaskStatusDto dto,
        CancellationToken cancellationToken)
    {
        return ToResult(await taskService.ChangeStatusAsync(id, dto.Status.GetValueOrDefault(), cancellationToken));
    }

    [HttpPost("{id:guid}/archive")]
    [ProducesResponseType<TaskResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TaskResponseDto>> Archive(Guid id, CancellationToken cancellationToken)
    {
        return ToResult(await taskService.ArchiveAsync(id, cancellationToken));
    }

    [HttpPost("{id:guid}/unarchive")]
    [ProducesResponseType<TaskResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TaskResponseDto>> Unarchive(Guid id, CancellationToken cancellationToken)
    {
        return ToResult(await taskService.UnarchiveAsync(id, cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (!await taskService.DeleteAsync(id, cancellationToken))
        {
            return NotFound();
        }

        return NoContent();
    }

    private ActionResult<TaskResponseDto> ToResult(TaskResponseDto? task)
    {
        if (task is null)
        {
            return NotFound();
        }

        return Ok(task);
    }
}
