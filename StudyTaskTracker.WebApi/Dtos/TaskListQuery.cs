using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace StudyTaskTracker.WebApi.Dtos;

public sealed class TaskListQuery : IValidatableObject
{
    [StringLength(150)]
    public string? Search { get; init => field = value?.Trim(); }

    [StringLength(80)]
    public string? Course { get; init => field = value?.Trim(); }

    public bool? IsCompleted { get; init; }
    public DateOnly? DueFrom { get; init; }
    public DateOnly? DueTo { get; init; }
    public TaskSortOrder Sort { get; init; }

    [Range(0, int.MaxValue)]
    public int Offset { get; init; }

    [Range(1, 100)]
    public int? Limit { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DueFrom > DueTo)
        {
            yield return new ValidationResult("The start date must be on or before the end date.",
                [nameof(DueFrom), nameof(DueTo)]);
        }
    }
}

[JsonConverter(typeof(JsonStringEnumConverter<TaskSortOrder>))]
public enum TaskSortOrder
{
    Id,
    DueDate,
    DueDateDescending
}
