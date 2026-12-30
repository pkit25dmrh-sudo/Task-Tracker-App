using TaskTracker.App.Interfaces;
using TaskTracker.App.Models;
using TaskTracker.App.UI;

namespace TaskTracker.App.Services
{
    /// <summary>
    /// Simple concrete implementation of IAssigneeNotifier. Swapping this out
    /// for e.g. an EmailAssigneeNotifier elsewhere would require no changes
    /// to any calling code - demonstrates interface-based polymorphism.
    /// </summary>
    public class ConsoleAssigneeNotifier : IAssigneeNotifier
    {
        public void NotifyOverdue(TaskItem task)
        {
            ConsoleUI.WriteOverdue($"  !! OVERDUE: '{task.Title}' was due {task.DueDate:yyyy-MM-dd} (assigned to {task.AssignedTo})");
        }
    }
}
