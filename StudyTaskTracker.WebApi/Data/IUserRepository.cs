using StudyTaskTracker.WebApi.Models;

namespace StudyTaskTracker.WebApi.Data;

public interface IUserRepository
{
    User? FindByUsername(string normalizedUsername);
    bool TryAdd(User user);
}
