using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StudyTaskTracker.WebApi.Data;
using StudyTaskTracker.WebApi.Dtos;

namespace StudyTaskTracker.Tests;

internal sealed class TrackerApi : WebApplicationFactory<Program>
{
    public TrackerApi()
    {
        ClientOptions.AllowAutoRedirect = false;
        ClientOptions.BaseAddress = new Uri("https://localhost");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureLogging(logging => logging.SetMinimumLevel(LogLevel.Warning));
        builder.ConfigureTestServices(services =>
        {
            services.AddDataProtection().UseEphemeralDataProtectionProvider();

            // An in-memory SQLite database lives as long as its connection stays open.
            services.AddSingleton(_ =>
            {
                var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
                connection.Open();
                return connection;
            });
            services.ConfigureDbContext<TrackerDbContext>((provider, options) =>
                options.UseSqlite(provider.GetRequiredService<SqliteConnection>()));
        });
    }

    public async Task<HttpClient> CreateSignedInClientAsync(string username = "alice")
    {
        var client = CreateClient();
        var credentials = new { username, password = "study-session-2026" };
        using var registration = await client.PostAsJsonAsync("/api/auth/register", credentials);
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        using var login = await client.PostAsJsonAsync("/api/auth/login", credentials);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        return client;
    }

    public static async Task<TaskResponse> CreateTaskAsync(
        HttpClient client, string title, string course, DateOnly dueDate)
    {
        using var response = await client.PostAsJsonAsync("/api/tasks", new { title, course, dueDate });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var task = await response.Content.ReadFromJsonAsync<TaskResponse>();
        Assert.NotNull(task);
        Assert.Equal($"/api/tasks/{task.Id}", response.Headers.Location?.AbsolutePath);
        return task;
    }

    public static async Task<TaskResponse[]> ListTasksAsync(HttpClient client, string query = "")
    {
        var tasks = await client.GetFromJsonAsync<TaskResponse[]>("/api/tasks" + query);
        Assert.NotNull(tasks);
        return tasks;
    }
}
