using Microsoft.EntityFrameworkCore;
using StudyTaskTracker.WebApi.Models;

namespace StudyTaskTracker.WebApi.Data;

internal sealed class SqliteTaskRepository(TrackerDbContext database) : ITaskRepository
{
    public IReadOnlyList<StudyTask> ListForOwner(int ownerId)
    {
        return database.StudyTasks.AsNoTracking()
            .Where(task => task.OwnerId == ownerId)
            .OrderBy(task => task.Id)
            .ToList();
    }

    public StudyTask? FindForOwner(int ownerId, int id)
    {
        return database.StudyTasks.SingleOrDefault(task => task.OwnerId == ownerId && task.Id == id);
    }

    public bool ExistsForAnotherOwner(int ownerId, int id)
    {
        return database.StudyTasks.Any(task => task.Id == id && task.OwnerId != ownerId);
    }

    public void Add(StudyTask task)
    {
        using var transaction = database.Database.BeginTransaction();
        EnsureCourseExists(task);
        database.StudyTasks.Add(task);
        database.SaveChanges();
        transaction.Commit();
    }

    public bool Update(StudyTask task)
    {
        using var transaction = database.Database.BeginTransaction();
        EnsureCourseExists(task);
        if (!SaveChanges())
        {
            return false;
        }

        transaction.Commit();
        return true;
    }

    public bool Delete(StudyTask task)
    {
        database.StudyTasks.Remove(task);
        return SaveChanges();
    }

    private void EnsureCourseExists(StudyTask task)
    {
        database.Database.ExecuteSqlInterpolated($"""
            INSERT INTO "Courses" ("OwnerId", "Name")
            VALUES ({task.OwnerId}, {task.Course})
            ON CONFLICT ("OwnerId", "Name") DO NOTHING;
            """);
    }

    private bool SaveChanges()
    {
        try
        {
            database.SaveChanges();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            // The task was deleted by another request before the write.
            return false;
        }
    }
}
