namespace TaskTracker.App.Exceptions
{
    /// <summary>Thrown when a task lookup by ID fails to find a match.</summary>
    public class TaskNotFoundException : Exception
    {
        public TaskNotFoundException(string message) : base(message) { }
    }
}
