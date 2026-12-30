using System.Text.Json;
using TaskTracker.App.Exceptions;
using TaskTracker.App.Interfaces;
using TaskTracker.App.Models;

namespace TaskTracker.App.Services
{
    /// <summary>
    /// Persists user accounts to users.json. Structurally mirrors
    /// JsonTaskRepository - same robust "missing file" / "malformed data"
    /// handling, just for a different model type.
    /// </summary>
    public class JsonUserRepository : IUserRepository
    {
        private readonly string _filePath;
        private readonly IAppLogger _logger;
        private readonly JsonSerializerOptions _options = new() { WriteIndented = true };

        public JsonUserRepository(string filePath, IAppLogger logger)
        {
            _filePath = filePath;
            _logger = logger;
        }

        public List<User> LoadAll()
        {
            if (!File.Exists(_filePath))
            {
                _logger.Log($"User data file '{_filePath}' not found. Starting with no accounts (will be seeded).");
                return new List<User>();
            }

            try
            {
                string json = File.ReadAllText(_filePath);
                if (string.IsNullOrWhiteSpace(json)) return new List<User>();

                var users = JsonSerializer.Deserialize<List<User>>(json, _options);
                return users ?? new List<User>();
            }
            catch (JsonException ex)
            {
                _logger.Log($"ERROR: Malformed JSON in '{_filePath}': {ex.Message}");
                throw new InvalidTaskDataException(
                    $"The user data file '{_filePath}' appears to be corrupted: {ex.Message}");
            }
            catch (IOException ex)
            {
                _logger.Log($"ERROR: Could not read '{_filePath}': {ex.Message}");
                throw;
            }
        }

        public void SaveAll(List<User> users)
        {
            try
            {
                string json = JsonSerializer.Serialize(users, _options);
                File.WriteAllText(_filePath, json);
                _logger.Log($"Saved {users.Count} user account(s) to '{_filePath}'.");
            }
            catch (IOException ex)
            {
                _logger.Log($"ERROR: Could not write to '{_filePath}': {ex.Message}");
                throw;
            }
        }
    }
}
