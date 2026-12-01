namespace StudyTaskTracker.WebApi.Models;

public sealed class User
{
    public const int DemoId = 1;

    public int Id { get; init; }
    public string Username { get; init; } = string.Empty;
    public string NormalizedUsername { get; init; } = string.Empty;
    public string? PasswordHash { get; internal set; }
}
