namespace StudyTaskTracker.WebApi.Dtos;

public sealed class TaskCompletionRequest
{
    public required bool IsCompleted { get; init; }
}
