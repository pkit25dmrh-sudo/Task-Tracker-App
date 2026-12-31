using TaskTracker.App.Models;

namespace TaskTracker.App.Interfaces
{
    /// <summary>Repository pattern: abstracts how/where TaskItems are persisted.</summary>
    public interface ITaskRepository : IRepository<TaskItem>
    {
    }
}
