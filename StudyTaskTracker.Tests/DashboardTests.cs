using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace StudyTaskTracker.Tests;

public sealed class DashboardTests
{
    [Fact]
    public async Task DashboardLoadsBeforeLoginAndTaskDataStaysPrivate()
    {
        using var api = new TrackerApi();
        using var client = api.CreateClient();

        string html = await client.GetStringAsync("/");
        foreach (string asset in new[] { "/tracker.js", "/styles.css" })
        {
            Assert.Contains(asset, html);
            using var response = await client.GetAsync(asset);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        using var tasks = await client.GetAsync("/api/tasks");
        Assert.Equal(HttpStatusCode.Unauthorized, tasks.StatusCode);
    }

    [Fact]
    public async Task SwaggerDocumentsProtectedCompletionAndLogout()
    {
        using var api = new TrackerApi();
        using var client = api.CreateClient();
        var document = await client.GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");
        var paths = document.GetProperty("paths");
        var completion = paths.GetProperty("/api/tasks/{id}/completion").GetProperty("patch");
        var responses = completion.GetProperty("responses");
        foreach (string status in new[] { "204", "400", "401", "403", "404" })
        {
            Assert.True(responses.TryGetProperty(status, out _), $"Missing PATCH response {status}");
        }

        var logout = paths.GetProperty("/api/auth/logout").GetProperty("post");
        Assert.True(logout.GetProperty("responses").TryGetProperty("204", out _));
    }
}
