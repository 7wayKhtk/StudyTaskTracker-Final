# Study Task Tracker defense

## Prepare the demonstration

Use the .NET 10 SDK. Open a terminal at the repository root and run these commands in order.

```sh
dotnet test
dotnet run --project StudyTaskTracker.WebApi -- --seed-demo
dotnet run --project StudyTaskTracker.WebApi
```

Save the username and password printed by the second command. Each run creates a new sample account. The third command starts the API and stays running.

Open [Swagger](http://localhost:5075/swagger) in a regular browser window and the [dashboard](http://localhost:5075/) in a private window. This gives you two independent login cookies. Use **Try it out** and **Execute** for the Swagger requests.

## Show the database and sample account

1. Open `StudyTaskTracker.WebApi/study-task-tracker-final.db` in a SQLite viewer. Run [queries.sql](queries.sql) one statement at a time. Show the three applied migrations and the foreign keys. A successful `foreign_key_check` returns no rows.
2. Point out the primary keys `Users.Id`, `StudyTasks.Id` and `Courses(OwnerId, Name)`. A task references its owner and the pair `(OwnerId, Course)`. This lets two students use the same course name and keeps their work separate.
3. Sign in to the private dashboard with the generated account. On the day you seed the database, expect **8 tasks, 2 done, 6 pending, 2 overdue**. Select **Databases** and search for `SQL` to find the join exercise.
4. Open [Swagger](http://localhost:5075/swagger) in another tab of that private window. Show `GET /api/tasks/summary` and compare the course totals with the last SQL query. Its left join keeps courses with zero tasks in the report. An overdue task is unfinished and due before the server's current date.

## Demonstrate the API with a new student

In the regular window, keep the private session signed in for the ownership check. If this browser already has a session, call `POST /api/auth/logout` first.

| Step | Request in Swagger | Expected result |
| --- | --- | --- |
| 1 | `GET /api/tasks` before login | `401` because the list is protected |
| 2 | `POST /api/auth/register` with the account below | `201` with an ID and username. A duplicate returns `409`. |
| 3 | `POST /api/auth/login` with the same body, then `GET /api/auth/me` | Both return `200` with the new student's identity. |
| 4 | `POST /api/tasks` with the task below, first replacing the title with spaces | `400` with a title validation error |
| 5 | Repeat with the valid title | `201` with a task ID and a Location header. Copy the ID. |
| 6 | `GET /api/tasks/{id}` and `GET /api/tasks` | Both return `200`. The new account sees only its task. |
| 7 | `PUT /api/tasks/{id}` with the updated task below | `204`. Read it back to see the new title. |
| 8 | `PATCH /api/tasks/{id}/completion` with `{"isCompleted": true}` | `204`. The report now shows one completed task. |
| 9 | In **private Swagger**, try `DELETE /api/tasks/{id}` with the copied ID | `403`. The sample account is signed in and the task belongs to the new student. |
| 10 | Back in **regular Swagger**, read the task, delete it, then read it again | `200`, `204`, then `404`. The forbidden attempt left the task intact. |
| 11 | `POST /api/auth/logout`, then `GET /api/auth/me` | `204`, then `401` |

### Example account

Use a fresh username on each run and a password reserved for this local demo.

```json
{ "username": "student01", "password": "local-demo-study-123" }
```

### New task

```json
{ "title": "Draft lab report", "course": "Databases", "dueDate": "2027-01-15" }
```

### Updated task

```json
{ "title": "Review lab report", "course": "Databases", "dueDate": "2027-01-16", "isCompleted": false }
```

## Trace a request in the code

- [Program.cs](StudyTaskTracker.WebApi/Program.cs) registers services, repository interfaces, EF Core, password hashing and cookie authentication. Startup applies [migrations](StudyTaskTracker.WebApi/Data/Migrations).
- [AccountService](StudyTaskTracker.WebApi/Services/AccountService.cs) checks username uniqueness and uses ASP.NET Core's salted password hasher. [AuthController](StudyTaskTracker.WebApi/Controllers/AuthController.cs) issues an HTTP-only cookie after verification. The login expires after one hour.
- [TasksController](StudyTaskTracker.WebApi/Controllers/TasksController.cs) requires authentication and reads the owner ID from the signed-in user's claims. [Request DTOs](StudyTaskTracker.WebApi/Dtos) define required fields and input limits. ASP.NET Core returns validation errors before the action runs.
- [TaskService](StudyTaskTracker.WebApi/Services/TaskService.cs) trims input, distinguishes missing tasks from another owner's tasks, and calculates summary totals. The controller maps the outcome to an HTTP status.
- [SqliteTaskRepository](StudyTaskTracker.WebApi/Data/SqliteTaskRepository.cs) filters by owner, creates courses and tasks in a transaction, and runs the grouped report through [TrackerDbContext](StudyTaskTracker.WebApi/Data/TrackerDbContext.cs). The [dashboard](StudyTaskTracker.WebApi/wwwroot/tracker.js) uses the same endpoints as Swagger.

## Explain how the project evolved

| Earlier version | What carried forward |
| --- | --- |
| [01 · Basic console](https://github.com/7wayKhtk/StudyTaskTracker/tree/3fe150b3f54f743294119c2892eb3d4d80eb8299/Milestone01_BasicConsole) | The initial JSON task list established the coursework and due-date workflow. |
| [02 · Object-oriented console](https://github.com/7wayKhtk/StudyTaskTracker/tree/3fe150b3f54f743294119c2892eb3d4d80eb8299/Milestone02_OOP) | The `StudyTask` model brought task details and completion behavior together. |
| [03 · Layered console](https://github.com/7wayKhtk/StudyTaskTracker/tree/3fe150b3f54f743294119c2892eb3d4d80eb8299/Milestone03_LayeredConsole) | Services, repositories and ownership separated account and task logic from user input. |
| [04 · Database](https://github.com/7wayKhtk/StudyTaskTracker/tree/3fe150b3f54f743294119c2892eb3d4d80eb8299/Milestone04_Database) | EF Core and SQLite introduced relational persistence and queries. |
| [05 · Web API](https://github.com/7wayKhtk/StudyTaskTracker/tree/3fe150b3f54f743294119c2892eb3d4d80eb8299/Milestone05_WebAPI) | Controllers, DTOs and Swagger exposed CRUD for a shared demo user. |
| [Final version](README.md) | Migrations preserve existing records. Private accounts, owner-specific courses, filtering, reports, the dashboard and [integration tests](StudyTaskTracker.Tests) complete the application. |
