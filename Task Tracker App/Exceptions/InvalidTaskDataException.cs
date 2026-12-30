namespace TaskTracker.App.Exceptions
{
    /// <summary>Thrown when task input data fails validation, or stored data is corrupted.</summary>
    public class InvalidTaskDataException : Exception
    {
        public InvalidTaskDataException(string message) : base(message) { }
    }
}
