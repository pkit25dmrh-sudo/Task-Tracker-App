namespace TaskTracker.App.Models
{
    /// <summary>
    /// A login account. NOTE: the password is stored as plain text in
    /// users.json for simplicity in this coursework project - this is NOT
    /// how real production systems should handle passwords (they should be
    /// salted + hashed). Flagging this honestly rather than pretending it's
    /// production-secure.
    /// </summary>
    public class User
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public UserRole Role { get; set; }
    }
}
