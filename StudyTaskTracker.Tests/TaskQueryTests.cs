using System.Net;
using System.Net.Http.Json;

namespace StudyTaskTracker.Tests;

public sealed class TaskQueryTests
{
    [Fact]
    public async Task FiltersAreCombinedBeforeSortingAndPaging()
    {
        using var api = new TrackerApi();
        using var alice = await api.CreateSignedInClientAsync("alice");
        using var bob = await api.CreateSignedInClientAsync("bob");
        var start = new DateOnly(2026, 12, 10);
        var end = start.AddDays(2);
        await TrackerApi.CreateTaskAsync(bob, "SQL exercises", "Databases", start);
        await TrackerApi.CreateTaskAsync(alice, "SQL exercises", "Databases", start.AddDays(-1));
        await TrackerApi.CreateTaskAsync(alice, "SQL exercises", "Databases", end.AddDays(1));
        await TrackerApi.CreateTaskAsync(alice, "SQL exercises", "databases", start);
        await TrackerApi.CreateTaskAsync(alice, "Plan report", "Databases", start);
        var done = await TrackerApi.CreateTaskAsync(alice, "SQL review", "Databases", start);
        using var update = await alice.PutAsJsonAsync($"/api/tasks/{done.Id}", done with { IsCompleted = true });
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);

        var later = await TrackerApi.CreateTaskAsync(alice, "SQL presentation", "Databases", end);
        var first = await TrackerApi.CreateTaskAsync(alice, "SQL notes", "Databases", start);
        var second = await TrackerApi.CreateTaskAsync(alice, "SQL lab", "Databases", start);
        const string filters = "?search=sql&course=Databases&isCompleted=false&dueFrom=2026-12-10&dueTo=2026-12-12";
        const string page = filters + "&sort=DueDate&limit=2";
        Assert.Equal([first, second], await TrackerApi.ListTasksAsync(alice, page));
        Assert.Equal([later], await TrackerApi.ListTasksAsync(alice, page + "&offset=2"));
        Assert.Empty(await TrackerApi.ListTasksAsync(alice, page + "&offset=4"));
        Assert.Equal([later, first, second], await TrackerApi.ListTasksAsync(alice, filters + "&sort=DueDateDescending"));
    }

    [Fact]
    public async Task SearchTreatsSqlWildcardsAndEscapeCharactersLiterally()
    {
        using var api = new TrackerApi();
        using var client = await api.CreateSignedInClientAsync();
        var dueDate = new DateOnly(2026, 12, 10);
        var match = await TrackerApi.CreateTaskAsync(client, "Check 50%_~ sample", "Statistics", dueDate);
        await TrackerApi.CreateTaskAsync(client, "Check 500X~ sample", "Statistics", dueDate);
        await TrackerApi.CreateTaskAsync(client, "Check 50%X~ sample", "Statistics", dueDate);
        string query = "?search=" + Uri.EscapeDataString("50%_~");
        Assert.Equal([match], await TrackerApi.ListTasksAsync(client, query));
    }

    [Theory]
    [InlineData("limit=0")]
    [InlineData("limit=101")]
    [InlineData("offset=-1")]
    [InlineData("sort=unknown")]
    [InlineData("dueFrom=2026-12-15&dueTo=2026-12-10")]
    public async Task InvalidQueriesReturnBadRequest(string query)
    {
        using var api = new TrackerApi();
        using var client = await api.CreateSignedInClientAsync();
        using var result = await client.GetAsync("/api/tasks?" + query);
        Assert.Equal(HttpStatusCode.BadRequest, result.StatusCode);
    }
}
