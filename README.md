# Study Task Tracker

An ASP.NET Core Web API for tracking coursework and due dates. The final project builds on the task routes and controller, service, and repository layers from [Milestone 05](https://github.com/7wayKhtk/StudyTaskTracker/tree/3fe150b3f54f743294119c2892eb3d4d80eb8299/Milestone05_WebAPI).

## Run locally

With the .NET 10 SDK installed, run this command from the repository root.

```sh
dotnet run --project StudyTaskTracker.WebApi
```

The API applies the `InitialCreate` EF Core migration on startup. It creates a separate SQLite database, `StudyTaskTracker.WebApi/study-task-tracker-final.db`, with `Users` and `StudyTasks` tables. Each task references its owner through `OwnerId`. The task routes currently use the seeded demo account for local testing.

Open [Swagger UI](http://localhost:5075/swagger) and run `GET /api/tasks`. Try `POST /api/tasks` with the following body, then use the returned ID to get, update, or delete that task.

```json
{
  "title": "Finish lab report",
  "course": "Databases",
  "dueDate": "2026-12-10"
}
```
