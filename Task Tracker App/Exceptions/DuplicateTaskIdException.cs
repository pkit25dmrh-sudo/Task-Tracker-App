namespace TaskTracker.App.Exceptions
{
    /// <summary>Thrown when attempting to add a task whose ID already exists.</summary>
    public class DuplicateTaskIdException : Exception
    {
        public DuplicateTaskIdException(string message) : base(message) { }
    }
}
