using System.Text.Json.Serialization;

namespace TaskTracker.App.Models
{
    /// <summary>
    /// Named TaskStatusType (not TaskStatus) to avoid clashing with
    /// System.Threading.Tasks.TaskStatus.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum TaskStatusType
    {
        ToDo,
        InProgress,
        Done
    }
}
