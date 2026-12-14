# Study Task Tracker

An ASP.NET Core Web API for tracking coursework and due dates. The final project builds on the task routes and controller, service, and repository layers from [Milestone 05](https://github.com/7wayKhtk/StudyTaskTracker/tree/3fe150b3f54f743294119c2892eb3d4d80eb8299/Milestone05_WebAPI).

## Run locally

With the .NET 10 SDK installed, run this command from the repository root.

```sh
dotnet run --project StudyTaskTracker.WebApi
```

The API applies EF Core migrations on startup. The SQLite database at `StudyTaskTracker.WebApi/study-task-tracker-final.db` contains `Users`, `Courses`, and `StudyTasks`. Each task references its owner through `OwnerId` and one of that owner's courses through the pair `(OwnerId, Course)`.

## Run the integration tests

From the repository root, run the suite with the .NET 10 SDK.

```sh
dotnet test
```

Each test uses a fresh in-memory SQLite database. The API tests start ASP.NET Core in the test process and exercise registration, login cookies, task ownership, CRUD, validation, search, pagination, and course summaries. A migration test checks that older tasks keep their IDs and owners when the API creates course records.

To demonstrate the ownership check alone, run `dotnet test --filter FullyQualifiedName~OwnershipComesFromTheSession`. The test signs in as Alice and Bob, creates a task as Alice, and checks that Bob receives `403 Forbidden` when he tries to read, edit, or delete it.

## Load sample data for the defense

From the repository root, run the sample data command.

```sh
dotnet run --project StudyTaskTracker.WebApi -- --seed-demo
```

Each run adds a sample account with eight tasks across three courses. The due dates are relative to the day you run it and include completed, overdue, and upcoming coursework. The command prints a generated username and password, then exits. [Start the API](#run-locally), [sign in](#log-in-and-verify-the-session) with those credentials, and use `GET /api/tasks` to see the sample tasks.

## Register an account

In Swagger, send `POST /api/auth/register` with a username and password.

```json
{
  "username": "alice",
  "password": "learn-local-track-2026"
}
```

Registration returns `201 Created` with the account ID and username. It returns `400 Bad Request` for invalid input and `409 Conflict` if the username is already registered, regardless of capitalization. ASP.NET Core hashes the password before the repository stores the account.

## Log in and verify the session

1. In a fresh private browser window, open [Swagger UI](http://localhost:5075/swagger) and run `GET /api/auth/me`. Expect `401 Unauthorized`.
2. Send `POST /api/auth/login` with the username and password you registered. Expect `200 OK` with your account ID and username. The browser stores a session cookie valid for one hour.
3. Run `GET /api/auth/me` in the same window. Expect `200 OK` with your account ID and username.

For a command-line client, save the cookie from login and send it with your next request. The browser sends the cookie automatically in Swagger.

## Try task ownership

Sign in as `alice` and send `POST /api/tasks` in Swagger. The API assigns the task to your account.

```json
{
  "title": "Finish lab report",
  "course": "Databases",
  "dueDate": "2026-12-10"
}
```

1. Note the ID in the `201 Created` response. Run `GET /api/tasks` and find your task.
2. Register and sign in as `bob` in a separate browser profile. His list contains only his own tasks. Trying to read, update, or delete Alice's task by ID returns `403 Forbidden`.
3. Use Alice's session to update the task with `PUT /api/tasks/{id}`. Include the same task fields and set `"isCompleted": true`. Update and delete return `204 No Content` when they succeed. After deletion, fetching the task returns `404 Not Found`.
4. Open Swagger in a session without a login and try `GET /api/tasks`. Expect `401 Unauthorized`.

Tasks created before authentication was required are stored under the original demo account in SQLite.

## Search and filter your tasks

Sign in and use the optional query parameters on `GET /api/tasks` in Swagger. The API applies them to your task list. A request without query parameters lists all your tasks in ID order.

| Parameter | Effect |
| --- | --- |
| `search` | Find text in the title. ASCII letters match regardless of case, and characters such as `%` and `_` match literally. |
| `course` | Match an exact course name, including its capitalization. |
| `isCompleted` | Filter completed tasks with `true` or pending tasks with `false`. |
| `dueFrom`, `dueTo` | Filter by inclusive due-date bounds in `YYYY-MM-DD` format. |
| `sort` | Use `Id`, `DueDate`, or `DueDateDescending`. Tasks with the same due date are ordered by ID. |
| `offset`, `limit` | Skip rows and cap the number returned after filtering and sorting. The offset starts at `0`. A supplied limit must be from `1` to `100`. |

The following request returns the first two pending Databases tasks in due-date order. Set `offset=2` with the same filters to get the next page.

```http
GET /api/tasks?course=Databases&isCompleted=false&sort=DueDate&offset=0&limit=2
```

## View your task summary

Sign in and call `GET /api/tasks/summary` in Swagger. The report shows total, completed, pending, and overdue tasks for your account and for each of your courses. Courses with zero tasks appear with zero counts.

`asOf` is the server's local date. An overdue task is pending with a due date before `asOf`. On the day you load the sample data, the report shows eight tasks, two completed, six pending, and two overdue.

## Inspect courses in SQLite

When you create or update a task, the API links it to your course using the `course` name in the request. Course names are case-sensitive within an account. The migration creates course rows from existing tasks and keeps their original names.

Run this query in a SQLite client to count tasks per course. Use your account ID from `GET /api/auth/me` in place of `2`.

```sql
SELECT c.Name, COUNT(t.Id) AS TaskCount
FROM Courses AS c
LEFT JOIN StudyTasks AS t ON t.OwnerId = c.OwnerId AND t.Course = c.Name
WHERE c.OwnerId = 2
GROUP BY c.Name
ORDER BY c.Name;
```
