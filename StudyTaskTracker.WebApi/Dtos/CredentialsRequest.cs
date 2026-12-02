using System.ComponentModel.DataAnnotations;

namespace StudyTaskTracker.WebApi.Dtos;

public sealed class CredentialsRequest
{
    [Required]
    [RegularExpression("[A-Za-z0-9._-]{3,30}",
        ErrorMessage = "Use 3 to 30 letters, numbers, dots, hyphens, or underscores for the username.")]
    public string Username
    {
        get;
        init => field = value?.Trim() ?? string.Empty;
    } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 8)]
    public string Password { get; init; } = string.Empty;
}
