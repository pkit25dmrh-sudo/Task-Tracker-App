namespace TaskTracker.App.Models
{
    /// <summary>Aggregated counts for the statistics dashboard feature.</summary>
    public record TaskStatistics(
        int Total,
        Dictionary<TaskStatusType, int> ByStatus,
        Dictionary<TaskPriority, int> ByPriority,
        double PercentComplete);
}
