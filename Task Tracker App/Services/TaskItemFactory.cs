using TaskTracker.App.Exceptions;
using TaskTracker.App.Models;

namespace TaskTracker.App.Services
{
    /// <summary>
    /// Factory pattern: centralises creation + validation of TaskItem objects
    /// so invalid tasks can never enter the system, and ID generation is consistent.
    /// </summary>
    public static class TaskItemFactory
    {
        public static TaskItem Create(string title, string description, DateTime dueDate,
            TaskPriority priority, string assignedTo)
        {
            if (string.IsNullOrWhiteSpace(title))
                throw new InvalidTaskDataException("Task title cannot be empty.");

            if (dueDate.Date < DateTime.Today)
                throw new InvalidTaskDataException("Due date cannot be in the past.");

            return new TaskItem
            {
                Id = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
                Title = title.Trim(),
                Description = (description ?? string.Empty).Trim(),
                DueDate = dueDate.Date,
                Priority = priority,
                AssignedTo = string.IsNullOrWhiteSpace(assignedTo) ? "Unassigned" : assignedTo.Trim(),
                Status = TaskStatusType.ToDo,
                CreatedDate = DateTime.Now
            };
        }
    }
}
