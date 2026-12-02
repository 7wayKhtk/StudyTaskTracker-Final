using Microsoft.AspNetCore.Identity;
using StudyTaskTracker.WebApi.Data;
using StudyTaskTracker.WebApi.Dtos;
using StudyTaskTracker.WebApi.Models;

namespace StudyTaskTracker.WebApi.Services;

public sealed class AccountService(IUserRepository users, IPasswordHasher<User> passwordHasher)
{
    public AccountResponse? Register(string username, string password)
    {
        string normalizedUsername = username.ToUpperInvariant();
        if (users.FindByUsername(normalizedUsername) is not null)
        {
            return null;
        }

        var user = new User { Username = username, NormalizedUsername = normalizedUsername };
        user.PasswordHash = passwordHasher.HashPassword(user, password);
        return users.TryAdd(user) ? new AccountResponse(user.Id, user.Username) : null;
    }

    public AccountResponse? Login(string username, string password)
    {
        User? user = users.FindByUsername(username.ToUpperInvariant());
        if (user?.PasswordHash is null ||
            passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password) == PasswordVerificationResult.Failed)
        {
            return null;
        }

        return new AccountResponse(user.Id, user.Username);
    }
}
