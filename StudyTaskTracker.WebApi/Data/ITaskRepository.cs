using StudyTaskTracker.WebApi.Dtos;
using StudyTaskTracker.WebApi.Models;

namespace StudyTaskTracker.WebApi.Data;

public interface ITaskRepository
{
    IReadOnlyList<StudyTask> ListForOwner(int ownerId, TaskListQuery options);
    IReadOnlyList<CourseTaskSummary> SummarizeCourses(int ownerId, DateOnly asOf);
    StudyTask? FindForOwner(int ownerId, int id);
    bool ExistsForAnotherOwner(int ownerId, int id);
    void Add(StudyTask task);
    bool Update(StudyTask task);
    bool SetCompletionForOwner(int ownerId, int id, bool isCompleted);
    bool Delete(StudyTask task);
}
