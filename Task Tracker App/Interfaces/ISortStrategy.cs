using TaskTracker.App.Models;

namespace TaskTracker.App.Interfaces
{
    /// <summary>Strategy pattern: each implementation sorts tasks a different way.</summary>
    public interface ISortStrategy
    {
        string Name { get; }
        List<TaskItem> Sort(List<TaskItem> tasks);
    }
}
