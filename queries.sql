-- Run these read-only statements against study-task-tracker-final.db.
-- Compare the rows for the username returned by GET /api/auth/me.

-- 1. Check migration history and relationships. A clean foreign key check returns zero rows.
SELECT MigrationId FROM "__EFMigrationsHistory" ORDER BY MigrationId;
PRAGMA foreign_key_list('StudyTasks');
PRAGMA foreign_key_check;

-- 2. Show account IDs without displaying password hashes.
SELECT Id, Username, PasswordHash IS NOT NULL AS HasLogin
FROM Users
ORDER BY Id;

-- 3. Filter pending work and show the next deadlines for each owner.
SELECT u.Username, t.Id, t.Title, t.Course, t.DueDate
FROM StudyTasks AS t
JOIN Users AS u ON u.Id = t.OwnerId
WHERE t.IsCompleted = 0
ORDER BY u.Username, t.DueDate, t.Id;

-- 4. Reproduce the per-course report, including courses with no remaining tasks.
-- Matching both columns keeps identically named courses separate across users.
SELECT u.Username, c.Name AS Course,
       COUNT(t.Id) AS Total,
       COUNT(CASE WHEN t.IsCompleted = 1 THEN 1 END) AS Completed,
       COUNT(CASE WHEN t.IsCompleted = 0 THEN 1 END) AS Pending,
       COUNT(CASE WHEN t.IsCompleted = 0 AND t.DueDate < date('now', 'localtime')
                  THEN 1 END) AS Overdue
FROM Courses AS c
JOIN Users AS u ON u.Id = c.OwnerId
LEFT JOIN StudyTasks AS t ON t.OwnerId = c.OwnerId AND t.Course = c.Name
GROUP BY c.OwnerId, u.Username, c.Name
ORDER BY u.Username, c.Name;
