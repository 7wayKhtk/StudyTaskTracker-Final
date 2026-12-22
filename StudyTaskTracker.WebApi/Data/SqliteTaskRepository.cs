using Microsoft.EntityFrameworkCore;
using StudyTaskTracker.WebApi.Dtos;
using StudyTaskTracker.WebApi.Models;

namespace StudyTaskTracker.WebApi.Data;

internal sealed class SqliteTaskRepository(TrackerDbContext database) : ITaskRepository
{
    public IReadOnlyList<StudyTask> ListForOwner(int ownerId, TaskListQuery options)
    {
        IQueryable<StudyTask> query = database.StudyTasks.AsNoTracking()
            .Where(task => task.OwnerId == ownerId);

        if (options.Search is { Length: > 0 } search)
        {
            string escapedSearch = search.Replace("~", "~~").Replace("%", "~%").Replace("_", "~_");
            string pattern = $"%{escapedSearch}%";
            query = query.Where(task => EF.Functions.Like(task.Title, pattern, "~"));
        }

        if (options.Course is { Length: > 0 } course)
        {
            query = query.Where(task => task.Course == course);
        }

        if (options.IsCompleted is bool isCompleted)
        {
            query = query.Where(task => task.IsCompleted == isCompleted);
        }

        if (options.DueFrom is DateOnly dueFrom)
        {
            query = query.Where(task => task.DueDate >= dueFrom);
        }

        if (options.DueTo is DateOnly dueTo)
        {
            query = query.Where(task => task.DueDate <= dueTo);
        }

        IOrderedQueryable<StudyTask> ordered = options.Sort switch
        {
            TaskSortOrder.DueDate => query.OrderBy(task => task.DueDate).ThenBy(task => task.Id),
            TaskSortOrder.DueDateDescending => query.OrderByDescending(task => task.DueDate).ThenBy(task => task.Id),
            _ => query.OrderBy(task => task.Id)
        };

        IQueryable<StudyTask> page = options.Offset > 0 ? ordered.Skip(options.Offset) : ordered;
        if (options.Limit is int limit)
        {
            page = page.Take(limit);
        }

        return page.ToList();
    }

    public IReadOnlyList<CourseTaskSummary> SummarizeCourses(int ownerId, DateOnly asOf)
    {
        var summaries =
            from course in database.Set<Course>()
            where course.OwnerId == ownerId
            join task in database.StudyTasks
                on new { course.OwnerId, Course = course.Name } equals new { task.OwnerId, task.Course }
                into courseTasks
            from task in courseTasks.DefaultIfEmpty()
            group task by course.Name into tasks
            orderby tasks.Key
            select new CourseTaskSummary(
                tasks.Key,
                tasks.Count(task => task != null),
                tasks.Count(task => task != null && task.IsCompleted),
                tasks.Count(task => task != null && !task.IsCompleted && task.DueDate < asOf));

        return summaries.ToList();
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

    public bool SetCompletionForOwner(int ownerId, int id, bool isCompleted)
    {
        int affected = database.StudyTasks
            .Where(task => task.OwnerId == ownerId && task.Id == id)
            .ExecuteUpdate(update => update.SetProperty(task => task.IsCompleted, isCompleted));
        return affected == 1;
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
