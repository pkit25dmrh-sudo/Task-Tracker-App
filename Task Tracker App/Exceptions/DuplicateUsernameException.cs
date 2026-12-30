namespace TaskTracker.App.Exceptions
{
    public class DuplicateUsernameException : Exception
    {
        public DuplicateUsernameException(string message) : base(message) { }
    }
}
