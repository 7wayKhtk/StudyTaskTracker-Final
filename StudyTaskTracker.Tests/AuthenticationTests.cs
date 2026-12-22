using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StudyTaskTracker.WebApi.Data;
using StudyTaskTracker.WebApi.Dtos;

namespace StudyTaskTracker.Tests;

public sealed class AuthenticationTests
{
    [Fact]
    public async Task RegistrationAndLoginTreatUsernamesAsCaseInsensitive()
    {
        using var api = new TrackerApi();
        using var client = api.CreateClient();
        const string password = "strong example passphrase";
        using var registration = await client.PostAsJsonAsync("/api/auth/register", new { username = " Alice ", password });
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        var account = await registration.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(["id", "username"], account.EnumerateObject().Select(field => field.Name).Order());
        int id = account.GetProperty("id").GetInt32();
        Assert.Equal("Alice", account.GetProperty("username").GetString());

        using var duplicate = await client.PostAsJsonAsync("/api/auth/register", new { username = "ALICE", password });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        using var login = await client.PostAsJsonAsync("/api/auth/login", new { username = "alice", password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var expected = new AccountResponse(id, "Alice");
        Assert.Equal(expected, await login.Content.ReadFromJsonAsync<AccountResponse>());
        Assert.Equal(expected, await client.GetFromJsonAsync<AccountResponse>("/api/auth/me"));
    }

    [Fact]
    public async Task EqualPasswordsProduceDistinctStoredHashes()
    {
        using var api = new TrackerApi();
        using var client = api.CreateClient();
        const string password = "same password for both users";
        foreach (string username in new[] { "alice", "bob" })
        {
            using var registration = await client.PostAsJsonAsync("/api/auth/register", new { username, password });
            Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        }

        using var scope = api.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<TrackerDbContext>();
        var hashes = await database.Users
            .Where(user => user.Username == "alice" || user.Username == "bob")
            .Select(user => user.PasswordHash)
            .ToListAsync();
        Assert.Equal(2, hashes.Count);
        Assert.All(hashes, hash =>
        {
            Assert.False(string.IsNullOrEmpty(hash));
            Assert.DoesNotContain(password, hash);
        });
        Assert.NotEqual(hashes[0], hashes[1]);
    }

    [Theory]
    [InlineData("ab", "long-enough-password")]
    [InlineData("two words", "long-enough-password")]
    [InlineData("alice", "short")]
    [InlineData("alice", "        ")]
    public async Task InvalidRegistrationReturnsBadRequest(string username, string password)
    {
        using var api = new TrackerApi();
        using var client = api.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/auth/register", new { username, password });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task WrongPasswordDoesNotStartASession()
    {
        using var api = new TrackerApi();
        using var client = api.CreateClient();
        var credentials = new { username = "alice", password = "original password" };
        using var registration = await client.PostAsJsonAsync("/api/auth/register", credentials);
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);

        using var login = await client.PostAsJsonAsync("/api/auth/login", credentials with { password = "incorrect password" });
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
        using var current = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, current.StatusCode);
    }

    [Theory]
    [InlineData("GET", "/api/auth/me")]
    [InlineData("POST", "/api/auth/logout")]
    [InlineData("GET", "/api/tasks")]
    [InlineData("GET", "/api/tasks/summary")]
    [InlineData("GET", "/api/tasks/1")]
    [InlineData("POST", "/api/tasks")]
    [InlineData("PUT", "/api/tasks/1")]
    [InlineData("PATCH", "/api/tasks/1/completion")]
    [InlineData("DELETE", "/api/tasks/1")]
    public async Task ProtectedRoutesRejectAnonymousRequests(string method, string path)
    {
        using var api = new TrackerApi();
        using var client = api.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LogoutClearsThisClientsCookieAndProtectsPrivateData()
    {
        using var api = new TrackerApi();
        using var alice = await api.CreateSignedInClientAsync("alice");
        using var bob = await api.CreateSignedInClientAsync("bob");

        using var logout = await alice.PostAsync("/api/auth/logout", null);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        using var current = await alice.GetAsync("/api/auth/me");
        using var tasks = await alice.GetAsync("/api/tasks");
        Assert.Equal(HttpStatusCode.Unauthorized, current.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, tasks.StatusCode);
        Assert.Equal("bob", (await bob.GetFromJsonAsync<AccountResponse>("/api/auth/me"))?.Username);
    }
}
