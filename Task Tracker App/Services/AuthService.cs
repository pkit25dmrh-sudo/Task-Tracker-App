using TaskTracker.App.Exceptions;
using TaskTracker.App.Interfaces;
using TaskTracker.App.Models;

namespace TaskTracker.App.Services
{
    /// <summary>
    /// Handles login and team/account management. Deliberately keeps THREE
    /// SEPARATE Dictionary&lt;string, User&gt; lookups - one per role - rather
    /// than one combined dictionary. This means a login attempt is only ever
    /// checked against the dictionary for the role the person selected on the
    /// login screen, so an Admin's credentials are never even looked at when
    /// someone tries to log in as a Member, and vice versa.
    ///
    /// On first run (no users.json yet) it seeds three default accounts:
    ///   admin / password    (Admin)
    ///   manager / password  (Manager)
    ///   member / password   (Member)
    /// </summary>
    public class AuthService
    {
        private readonly IUserRepository _repository;
        private readonly IAppLogger _logger;
        private List<User> _users;

        private readonly Dictionary<string, User> _admins;
        private readonly Dictionary<string, User> _managers;
        private readonly Dictionary<string, User> _members;

        public AuthService(IUserRepository repository, IAppLogger logger)
        {
            _repository = repository;
            _logger = logger;
            _users = _repository.LoadAll();

            if (_users.Count == 0)
            {
                _users = SeedDefaultUsers();
                _repository.SaveAll(_users);
                _logger.Log("No user accounts found - seeded default admin/manager/member accounts.");
            }

            _admins = new Dictionary<string, User>(StringComparer.OrdinalIgnoreCase);
            _managers = new Dictionary<string, User>(StringComparer.OrdinalIgnoreCase);
            _members = new Dictionary<string, User>(StringComparer.OrdinalIgnoreCase);

            foreach (var user in _users)
            {
                GetLookupFor(user.Role)[user.Username] = user;
            }
        }

        private static List<User> SeedDefaultUsers() => new()
        {
            new User { Username = "admin", Password = "password", Role = UserRole.Admin },
            new User { Username = "manager", Password = "password", Role = UserRole.Manager },
            new User { Username = "member", Password = "password", Role = UserRole.Member },
        };

        private Dictionary<string, User> GetLookupFor(UserRole role) => role switch
        {
            UserRole.Admin => _admins,
            UserRole.Manager => _managers,
            UserRole.Member => _members,
            _ => throw new ArgumentOutOfRangeException(nameof(role))
        };

        /// <summary>
        /// Only checks the dictionary for the SELECTED role. A correct
        /// username+password pair under a different role will not match here.
        /// </summary>
        public User? Login(UserRole role, string username, string password)
        {
            var lookup = GetLookupFor(role);

            if (lookup.TryGetValue(username, out var user) && user.Password == password)
            {
                _logger.Log($"User '{username}' logged in as {role}.");
                return user;
            }

            _logger.Log($"Failed login attempt for username '{username}' as {role}.");
            return null;
        }

        /// <summary>Everyone except Admin accounts - the team the Admin/Manager manage.</summary>
        public List<User> GetTeam() => _users.Where(u => u.Role != UserRole.Admin).ToList();

        public IReadOnlyList<User> GetAllUsers() => _users.AsReadOnly();

        public bool UsernameExists(string username) =>
            _admins.ContainsKey(username) || _managers.ContainsKey(username) || _members.ContainsKey(username);

        /// <summary>Admin-only in the UI layer: creates a new Manager or Member account.</summary>
        public void AddUser(User user)
        {
            if (UsernameExists(user.Username))
                throw new DuplicateUsernameException($"Username '{user.Username}' already exists.");

            _users.Add(user);
            GetLookupFor(user.Role)[user.Username] = user;
            _repository.SaveAll(_users);
            _logger.Log($"Team member added: '{user.Username}' as {user.Role}.");
        }

        /// <summary>Admin-only in the UI layer: removes a Manager or Member account (never Admin).</summary>
        public bool RemoveUser(string username)
        {
            var user = _users.FirstOrDefault(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
            if (user is null) return false;

            _users.Remove(user);
            GetLookupFor(user.Role).Remove(user.Username);
            _repository.SaveAll(_users);
            _logger.Log($"Team member removed: '{user.Username}' ({user.Role}).");
            return true;
        }
    }
}
