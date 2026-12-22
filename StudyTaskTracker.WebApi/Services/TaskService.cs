using StudyTaskTracker.WebApi.Data;
using StudyTaskTracker.WebApi.Dtos;
using StudyTaskTracker.WebApi.Models;

namespace StudyTaskTracker.WebApi.Services;

public sealed class TaskService(ITaskRepository repository)
{
    public IReadOnlyList<StudyTask> List(int ownerId, TaskListQuery options)
    {
        return repository.ListForOwner(ownerId, options);
    }

    public TaskSummaryResponse Summarize(int ownerId)
    {
        DateOnly asOf = DateOnly.FromDateTime(DateTime.Today);
        IReadOnlyList<CourseTaskSummary> courses = repository.SummarizeCourses(ownerId, asOf);
        return new TaskSummaryResponse(asOf,
            courses.Sum(course => course.Total),
            courses.Sum(course => course.Completed),
            courses.Sum(course => course.Overdue),
            courses);
    }

    public (TaskOperationStatus Status, StudyTask? Task) Find(int ownerId, int id)
    {
        StudyTask? task = repository.FindForOwner(ownerId, id);
        if (task is not null)
        {
            return (TaskOperationStatus.Succeeded, task);
        }

        return (MissingTaskStatus(ownerId, id), null);
    }

    public StudyTask Add(int ownerId, string title, string course, DateOnly dueDate)
    {
        var task = new StudyTask(0, title.Trim(), course.Trim(), dueDate, ownerId);
        repository.Add(task);
        return task;
    }

    public TaskOperationStatus Update(int ownerId, int id, string title, string course, DateOnly dueDate, bool isCompleted)
    {
        var (status, task) = Find(ownerId, id);
        if (task is null)
        {
            return status;
        }

        task.UpdateDetails(title.Trim(), course.Trim(), dueDate, isCompleted);
        return repository.Update(task) ? TaskOperationStatus.Succeeded : TaskOperationStatus.NotFound;
    }

    public TaskOperationStatus SetCompletion(int ownerId, int id, bool isCompleted)
    {
        return repository.SetCompletionForOwner(ownerId, id, isCompleted)
            ? TaskOperationStatus.Succeeded
            : MissingTaskStatus(ownerId, id);
    }

    public TaskOperationStatus Delete(int ownerId, int id)
    {
        var (status, task) = Find(ownerId, id);
        if (task is null)
        {
            return status;
        }

        return repository.Delete(task) ? TaskOperationStatus.Succeeded : TaskOperationStatus.NotFound;
    }

    private TaskOperationStatus MissingTaskStatus(int ownerId, int id)
    {
        return repository.ExistsForAnotherOwner(ownerId, id)
            ? TaskOperationStatus.Forbidden
            : TaskOperationStatus.NotFound;
    }
}
