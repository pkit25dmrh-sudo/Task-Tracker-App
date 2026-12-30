namespace TaskTracker.App.Models
{
    /// <summary>
    /// Represents a single task in the tracker.
    /// Inherits from WorkItem and overrides GetSummary() (polymorphism).
    /// Implements IComparable so tasks have a natural default ordering (by due date).
    /// </summary>
    public class TaskItem : WorkItem, IComparable<TaskItem>
    {
        public string Description { get; set; } = string.Empty;
        public DateTime DueDate { get; set; }
        public TaskPriority Priority { get; set; } = TaskPriority.Medium;
        public TaskStatusType Status { get; set; } = TaskStatusType.ToDo;
        public string AssignedTo { get; set; } = "Unassigned";

        public override string GetSummary()
        {
            return $"[{Id}] {Title} | Priority: {Priority} | Status: {Status} | Due: {DueDate:yyyy-MM-dd} | Assigned to: {AssignedTo}";
        }

        public int CompareTo(TaskItem? other)
        {
            if (other is null) return 1;
            return DueDate.CompareTo(other.DueDate);
        }

        public override string ToString() => GetSummary();
    }
}
