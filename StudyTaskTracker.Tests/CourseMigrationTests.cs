using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StudyTaskTracker.WebApi.Data;
using StudyTaskTracker.WebApi.Models;

namespace StudyTaskTracker.Tests;

public sealed class CourseMigrationTests
{
    [Fact]
    public async Task UpgradePreservesTasksAndCreatesSeparateCoursesForEachOwner()
    {
        using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<TrackerDbContext>().UseSqlite(connection).Options;
        using var database = new TrackerDbContext(options);
        await database.Database.MigrateAsync("AddUserRegistration");

        // The earlier schema stored course names only on tasks.
        await database.Database.ExecuteSqlRawAsync("""
            INSERT INTO Users (Id, Username, NormalizedUsername) VALUES (2, 'alice', 'ALICE');
            INSERT INTO StudyTasks (Id, OwnerId, Title, Course, DueDate, IsCompleted) VALUES
                (7, 1, 'Read notes', 'Databases', '2026-12-10', 1),
                (8, 2, 'Finish lab', 'Databases', '2026-12-11', 0),
                (9, 2, 'Write report', 'Databases', '2026-12-12', 0);
            """);

        await database.Database.MigrateAsync();
        var courses = await database.Set<Course>().OrderBy(course => course.OwnerId).ToListAsync();
        Assert.Equal([1, 2], courses.Select(course => course.OwnerId));
        Assert.All(courses, course => Assert.Equal("Databases", course.Name));
        var tasks = await database.StudyTasks.OrderBy(task => task.Id).ToListAsync();
        Assert.Equal([7, 8, 9], tasks.Select(task => task.Id));
        Assert.Equal([1, 2, 2], tasks.Select(task => task.OwnerId));
        Assert.Equal(["Read notes", "Finish lab", "Write report"], tasks.Select(task => task.Title));
        Assert.All(tasks, task => Assert.Equal("Databases", task.Course));
        Assert.True(tasks[0].IsCompleted);
        Assert.Equal(new DateOnly(2026, 12, 11), tasks[1].DueDate);
    }
}
