using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using StudyTaskTracker.WebApi.Models;

namespace StudyTaskTracker.WebApi.Data;

internal static class DemoData
{
    public static (string Username, string Password) CreateAccount(
        TrackerDbContext database, IPasswordHasher<User> passwordHasher)
    {
        string username = $"demo-{RandomNumberGenerator.GetHexString(16, lowercase: true)}";
        string password = RandomNumberGenerator.GetHexString(32);
        var owner = new User { Username = username, NormalizedUsername = username.ToUpperInvariant() };
        owner.PasswordHash = passwordHasher.HashPassword(owner, password);

        using var transaction = database.Database.BeginTransaction();
        database.Users.Add(owner);
        database.SaveChanges();

        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        StudyTask[] tasks =
        [
            new(0, "Review the normalization notes", "Databases", today.AddDays(-6), owner.Id, isCompleted: true),
            new(0, "Write the SQL join exercise", "Databases", today.AddDays(-2), owner.Id),
            new(0, "Submit the database lab report", "Databases", today.AddDays(4), owner.Id),
            new(0, "Build a form with validation", "Web Development", today.AddDays(-4), owner.Id, isCompleted: true),
            new(0, "Test the API error responses", "Web Development", today, owner.Id),
            new(0, "Prepare the API demonstration", "Web Development", today.AddDays(7), owner.Id),
            new(0, "Solve the binary search practice set", "Algorithms", today.AddDays(-1), owner.Id),
            new(0, "Compare sorting algorithm runtimes", "Algorithms", today.AddDays(10), owner.Id)
        ];

        var courses = tasks.Select(task => task.Course)
            .Distinct(StringComparer.Ordinal)
            .Select(name => new Course { OwnerId = owner.Id, Name = name });
        database.Set<Course>().AddRange(courses);
        database.StudyTasks.AddRange(tasks);
        database.SaveChanges();
        transaction.Commit();

        return (username, password);
    }
}
