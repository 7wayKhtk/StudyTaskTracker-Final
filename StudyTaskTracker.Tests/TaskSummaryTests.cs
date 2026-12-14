using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using StudyTaskTracker.WebApi.Dtos;

namespace StudyTaskTracker.Tests;

public sealed class TaskSummaryTests
{
    [Fact]
    public async Task SummaryCountsOnlyTheOwnersTasksAndRetainsEmptyCourses()
    {
        using var api = new TrackerApi();
        using var alice = await api.CreateSignedInClientAsync("alice");
        using var bob = await api.CreateSignedInClientAsync("bob");
        var today = DateOnly.FromDateTime(DateTime.Today);
        var yesterday = today.AddDays(-1);
        await TrackerApi.CreateTaskAsync(bob, "Bob's notes", "Databases", yesterday);

        var empty = await alice.GetFromJsonAsync<JsonElement>("/api/tasks/summary");
        AssertCounts(empty, total: 0, completed: 0, pending: 0, overdue: 0);
        Assert.Empty(empty.GetProperty("courses").EnumerateArray());

        var finished = await TrackerApi.CreateTaskAsync(alice, "SQL exercises", "Databases", yesterday);
        using var update = await alice.PutAsJsonAsync($"/api/tasks/{finished.Id}", finished with { IsCompleted = true });
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        await TrackerApi.CreateTaskAsync(alice, "Prepare slides", "Databases", yesterday);
        var upcoming = await TrackerApi.CreateTaskAsync(alice, "Sort records", "Algorithms", today.AddDays(1));

        var summary = await alice.GetFromJsonAsync<JsonElement>("/api/tasks/summary");
        AssertCounts(summary, total: 3, completed: 1, pending: 2, overdue: 1);
        var courses = summary.GetProperty("courses");
        Assert.Equal(2, courses.GetArrayLength());
        Assert.Equal("Algorithms", courses[0].GetProperty("course").GetString());
        AssertCounts(courses[0], total: 1, completed: 0, pending: 1, overdue: 0);
        Assert.Equal("Databases", courses[1].GetProperty("course").GetString());
        AssertCounts(courses[1], total: 2, completed: 1, pending: 1, overdue: 1);

        using var deletion = await alice.DeleteAsync($"/api/tasks/{upcoming.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deletion.StatusCode);
        var afterDelete = await alice.GetFromJsonAsync<JsonElement>("/api/tasks/summary");
        AssertCounts(afterDelete, total: 2, completed: 1, pending: 1, overdue: 1);
        AssertCounts(afterDelete.GetProperty("courses")[0], total: 0, completed: 0, pending: 0, overdue: 0);
    }

    [Fact]
    public async Task ATaskBecomesOverdueOnlyAfterItsDueDate()
    {
        using var api = new TrackerApi();
        using var client = await api.CreateSignedInClientAsync();
        var dueDate = DateOnly.FromDateTime(DateTime.Today);
        await TrackerApi.CreateTaskAsync(client, "Finish lab", "Databases", dueDate);

        var summary = await client.GetFromJsonAsync<TaskSummaryResponse>("/api/tasks/summary");
        Assert.NotNull(summary);
        Assert.InRange(summary.AsOf, dueDate, DateOnly.FromDateTime(DateTime.Today));
        Assert.Equal(summary.AsOf > dueDate ? 1 : 0, summary.Overdue);
    }

    private static void AssertCounts(JsonElement report, int total, int completed, int pending, int overdue)
    {
        Assert.Equal(total, report.GetProperty("total").GetInt32());
        Assert.Equal(completed, report.GetProperty("completed").GetInt32());
        Assert.Equal(pending, report.GetProperty("pending").GetInt32());
        Assert.Equal(overdue, report.GetProperty("overdue").GetInt32());
    }
}
