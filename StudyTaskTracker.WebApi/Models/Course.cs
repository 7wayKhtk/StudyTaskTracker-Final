namespace StudyTaskTracker.WebApi.Models;

internal sealed class Course
{
    public int OwnerId { get; init; }
    public string Name { get; init; } = string.Empty;
}
