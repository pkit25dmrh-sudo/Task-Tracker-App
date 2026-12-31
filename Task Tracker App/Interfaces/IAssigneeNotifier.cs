using TaskTracker.App.Models;

namespace TaskTracker.App.Interfaces
{
    /// <summary>
    /// Separate small interface hierarchy (distinct from ISortStrategy) used to
    /// demonstrate interface-based polymorphism when flagging overdue tasks.
    /// </summary>
    public interface IAssigneeNotifier
    {
        void NotifyOverdue(TaskItem task);
    }
}
