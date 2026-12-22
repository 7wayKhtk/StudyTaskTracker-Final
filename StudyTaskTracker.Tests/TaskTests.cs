using System.Net;
using System.Net.Http.Json;
using StudyTaskTracker.WebApi.Dtos;

namespace StudyTaskTracker.Tests;

public sealed class TaskTests
{
    private static readonly DateOnly DueDate = new(2026, 12, 18);

    [Fact]
    public async Task OwnerCanCreateEditAndDeleteATask()
    {
        using var api = new TrackerApi();
        using var client = await api.CreateSignedInClientAsync();
        var task = await TrackerApi.CreateTaskAsync(client, " Read chapter 2 ", " Databases ", DueDate);
        Assert.Equal(new TaskResponse(task.Id, "Read chapter 2", "Databases", DueDate, false), task);
        string path = $"/api/tasks/{task.Id}";
        Assert.Equal(task, await client.GetFromJsonAsync<TaskResponse>(path));

        var changes = new
        {
            title = "Review sorting",
            course = "Algorithms",
            dueDate = DueDate.AddDays(1),
            isCompleted = true
        };
        using var update = await client.PutAsJsonAsync(path, changes);
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        var expected = new TaskResponse(task.Id, changes.title, changes.course, changes.dueDate, true);
        Assert.Equal(expected, await client.GetFromJsonAsync<TaskResponse>(path));

        using var deletion = await client.DeleteAsync(path);
        Assert.Equal(HttpStatusCode.NoContent, deletion.StatusCode);
        using var readMissing = await client.GetAsync(path);
        using var updateMissing = await client.PutAsJsonAsync(path, changes);
        using var deleteMissing = await client.DeleteAsync(path);
        Assert.Equal(HttpStatusCode.NotFound, readMissing.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, updateMissing.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deleteMissing.StatusCode);
    }

    [Fact]
    public async Task OwnershipComesFromTheSessionAndProtectsEveryTaskOperation()
    {
        using var api = new TrackerApi();
        using var alice = await api.CreateSignedInClientAsync("alice");
        using var bob = await api.CreateSignedInClientAsync("bob");
        var bobAccount = await bob.GetFromJsonAsync<AccountResponse>("/api/auth/me");
        Assert.NotNull(bobAccount);

        var input = new { title = "Alice's notes", course = "Databases", dueDate = DueDate, ownerId = bobAccount.Id };
        using var creation = await alice.PostAsJsonAsync("/api/tasks", input);
        Assert.Equal(HttpStatusCode.Created, creation.StatusCode);
        var task = await creation.Content.ReadFromJsonAsync<TaskResponse>();
        Assert.NotNull(task);
        string path = $"/api/tasks/{task.Id}";
        Assert.Equal([task], await TrackerApi.ListTasksAsync(alice));
        Assert.Empty(await TrackerApi.ListTasksAsync(bob));

        using var read = await bob.GetAsync(path);
        using var update = await bob.PutAsJsonAsync(path, task with { Title = "Changed", IsCompleted = true });
        using var complete = await bob.PatchAsJsonAsync(path + "/completion", new { isCompleted = true });
        using var deletion = await bob.DeleteAsync(path);
        Assert.Equal(HttpStatusCode.Forbidden, read.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, complete.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, deletion.StatusCode);
        Assert.Equal(task, await alice.GetFromJsonAsync<TaskResponse>(path));
    }

    [Fact]
    public async Task CompletionCanBeRetriedOrReversedWithoutReplacingTaskDetails()
    {
        using var api = new TrackerApi();
        using var client = await api.CreateSignedInClientAsync();
        var task = await TrackerApi.CreateTaskAsync(client, "Lab", "Databases", DueDate);
        string path = $"/api/tasks/{task.Id}";
        string completion = path + "/completion";
        foreach (bool isCompleted in new[] { true, true, false })
        {
            using var response = await client.PatchAsJsonAsync(completion, new { isCompleted, title = "Ignored" });
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            Assert.Equal(task with { IsCompleted = isCompleted }, await client.GetFromJsonAsync<TaskResponse>(path));
        }

        using var invalid = await client.PatchAsJsonAsync(completion, new { });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var deletion = await client.DeleteAsync(path);
        Assert.Equal(HttpStatusCode.NoContent, deletion.StatusCode);
        using var missing = await client.PatchAsJsonAsync(completion, new { isCompleted = true });
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task InvalidRequestsCannotCreateOrOverwriteTasks()
    {
        using var api = new TrackerApi();
        using var client = await api.CreateSignedInClientAsync();
        var invalid = new { title = "   ", course = "Databases", dueDate = DueDate };
        using var blankTitle = await client.PostAsJsonAsync("/api/tasks", invalid);
        using var missingDate = await client.PostAsJsonAsync("/api/tasks", new { title = "Lab", course = "Databases" });
        Assert.Equal(HttpStatusCode.BadRequest, blankTitle.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, missingDate.StatusCode);
        Assert.Empty(await TrackerApi.ListTasksAsync(client));

        var saved = await TrackerApi.CreateTaskAsync(client, "Lab", "Databases", DueDate);
        string path = $"/api/tasks/{saved.Id}";
        using var missingStatus = await client.PutAsJsonAsync(path, invalid with { title = "Changed" });
        Assert.Equal(HttpStatusCode.BadRequest, missingStatus.StatusCode);
        Assert.Equal(saved, await client.GetFromJsonAsync<TaskResponse>(path));
    }
}
