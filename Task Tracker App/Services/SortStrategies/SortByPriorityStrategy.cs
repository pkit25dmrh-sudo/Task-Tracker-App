using TaskTracker.App.Interfaces;
using TaskTracker.App.Models;

namespace TaskTracker.App.Services.SortStrategies
{
    /// <summary>
    /// Built-in sort (LINQ OrderByDescending), used alongside SortByDueDateStrategy's
    /// manual implementation for direct comparison, as the brief requests.
    /// Critical appears first because TaskPriority is declared Low..Critical ascending.
    /// </summary>
    public class SortByPriorityStrategy : ISortStrategy
    {
        public string Name => "Priority - Critical first (built-in LINQ sort)";

        public List<TaskItem> Sort(List<TaskItem> tasks)
        {
            return tasks.OrderByDescending(t => t.Priority).ToList();
        }
    }
}
