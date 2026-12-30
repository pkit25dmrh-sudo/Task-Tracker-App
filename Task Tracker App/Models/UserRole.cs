using System.Text.Json.Serialization;

namespace TaskTracker.App.Models
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum UserRole
    {
        Admin,
        Manager,
        Member
    }
}
