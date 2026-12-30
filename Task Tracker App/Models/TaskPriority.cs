using System.Text.Json.Serialization;

namespace TaskTracker.App.Models
{
    /// <summary>
    /// Priority levels for a task. Declared in ascending order of urgency
    /// so that Priority comparisons (e.g. OrderBy) sort naturally.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum TaskPriority
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Critical = 3
    }
}

