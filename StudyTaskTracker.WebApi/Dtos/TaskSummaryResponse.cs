namespace StudyTaskTracker.WebApi.Dtos;

public sealed record TaskSummaryResponse(
    DateOnly AsOf, int Total, int Completed, int Overdue, IReadOnlyList<CourseTaskSummary> Courses)
{
    public int Pending => Total - Completed;
}

public sealed record CourseTaskSummary(string Course, int Total, int Completed, int Overdue)
{
    public int Pending => Total - Completed;
}
