using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyTaskTracker.WebApi.Dtos;
using StudyTaskTracker.WebApi.Models;
using StudyTaskTracker.WebApi.Services;

namespace StudyTaskTracker.WebApi.Controllers;

[ApiController]
[Authorize]
[Route("api/tasks")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class TasksController(TaskService tasks) : ControllerBase
{
    private int OwnerId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!, CultureInfo.InvariantCulture);

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<TaskResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public ActionResult<IReadOnlyList<TaskResponse>> GetAll([FromQuery] TaskListQuery options)
    {
        return Ok(tasks.List(OwnerId, options).Select(TaskResponse.FromTask).ToList());
    }

    [HttpGet("summary")]
    [ProducesResponseType<TaskSummaryResponse>(StatusCodes.Status200OK)]
    public ActionResult<TaskSummaryResponse> GetSummary()
    {
        return Ok(tasks.Summarize(OwnerId));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<TaskResponse> GetById(int id)
    {
        var (status, task) = tasks.Find(OwnerId, id);
        return task is null ? ToResponse(status) : Ok(TaskResponse.FromTask(task));
    }

    [HttpPost]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public ActionResult<TaskResponse> Create(CreateTaskRequest request)
    {
        StudyTask task = tasks.Add(OwnerId, request.Title, request.Course, request.DueDate);
        return CreatedAtAction(nameof(GetById), new { id = task.Id }, TaskResponse.FromTask(task));
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Update(int id, UpdateTaskRequest request)
    {
        return ToResponse(tasks.Update(OwnerId, id, request.Title, request.Course, request.DueDate, request.IsCompleted));
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Delete(int id)
    {
        return ToResponse(tasks.Delete(OwnerId, id));
    }

    private ActionResult ToResponse(TaskOperationStatus status)
    {
        return status switch
        {
            TaskOperationStatus.Succeeded => NoContent(),
            TaskOperationStatus.Forbidden => Forbid(),
            TaskOperationStatus.NotFound => NotFound(),
            _ => throw new ArgumentOutOfRangeException(nameof(status))
        };
    }
}
