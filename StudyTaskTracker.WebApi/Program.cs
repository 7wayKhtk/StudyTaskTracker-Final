using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using StudyTaskTracker.WebApi.Data;
using StudyTaskTracker.WebApi.Models;
using StudyTaskTracker.WebApi.Services;

const string seedDemoArgument = "--seed-demo";
bool seedDemo = args.Contains(seedDemoArgument, StringComparer.Ordinal);
var builder = WebApplication.CreateBuilder(seedDemo
    ? args.Where(argument => argument != seedDemoArgument).ToArray()
    : args);

string connectionString = new SqliteConnectionStringBuilder
{
    DataSource = Path.Combine(builder.Environment.ContentRootPath, "study-task-tracker-final.db"),
    ForeignKeys = true
}.ToString();

builder.Services.AddDbContext<TrackerDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddScoped<ITaskRepository, SqliteTaskRepository>();
builder.Services.AddScoped<TaskService>();
builder.Services.AddScoped<IUserRepository, SqliteUserRepository>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.Configure<PasswordHasherOptions>(options => options.IterationCount = 210_000);
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "StudyTaskTracker.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(1);
        options.SlidingExpiration = false;
    });
builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Study Task Tracker",
        Version = "v1",
        Description = "Register and log in under Auth. The browser sends the session cookie automatically. " +
            "Use GET /api/auth/me to check the current account and POST /api/auth/logout to switch accounts."
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var database = scope.ServiceProvider.GetRequiredService<TrackerDbContext>();
    database.Database.Migrate();

    if (seedDemo)
    {
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        var (username, password) = DemoData.CreateAccount(database, passwordHasher);
        Console.WriteLine("Created a sample account for StudyTaskTracker.");
        Console.WriteLine($"Username {username}");
        Console.WriteLine($"Password {password}");
        return;
    }
}

app.UseExceptionHandler();
app.UseDefaultFiles();
app.UseStaticFiles();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.DocumentTitle = "Study Task Tracker API";
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Study Task Tracker v1");
    });
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
