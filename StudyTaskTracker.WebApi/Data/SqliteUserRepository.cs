using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StudyTaskTracker.WebApi.Models;

namespace StudyTaskTracker.WebApi.Data;

internal sealed class SqliteUserRepository(TrackerDbContext database) : IUserRepository
{
    private const int SqliteUniqueConstraint = 2067;

    public User? FindByUsername(string normalizedUsername)
    {
        return database.Users.AsNoTracking()
            .SingleOrDefault(user => user.NormalizedUsername == normalizedUsername);
    }

    public bool TryAdd(User user)
    {
        database.Users.Add(user);
        try
        {
            database.SaveChanges();
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqliteException
            { SqliteExtendedErrorCode: SqliteUniqueConstraint })
        {
            // Another request may have registered the same name during password hashing.
            database.Entry(user).State = EntityState.Detached;
            return false;
        }
    }
}
