namespace TaskTracker.App.Models
{
    /// <summary>
    /// Base class for anything trackable in the system. Demonstrates
    /// abstraction + inheritance: TaskItem derives from this.
    /// </summary>
    public abstract class WorkItem
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        /// <summary>
        /// Virtual method overridden by derived classes (polymorphism).
        /// </summary>
        public virtual string GetSummary()
        {
            return $"[{Id}] {Title}";
        }
    }
}
