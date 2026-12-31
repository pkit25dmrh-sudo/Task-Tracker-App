using TaskTracker.App.Models;

namespace TaskTracker.App.Interfaces
{
    /// <summary>Repository pattern for User accounts, mirroring ITaskRepository.</summary>
    public interface IUserRepository : IRepository<User>
    {
    }
}
