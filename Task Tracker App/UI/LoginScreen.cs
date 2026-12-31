using TaskTracker.App.Models;
using TaskTracker.App.Services;

namespace TaskTracker.App.UI
{
    /// <summary>
    /// First screen shown when the app starts. The person picks which role
    /// they're logging in as BEFORE entering credentials, and AuthService
    /// only checks that role's own lookup dictionary - logging in as Admin
    /// and as Member are genuinely separate lookups, not one shared table
    /// filtered afterwards.
    /// </summary>
    public static class LoginScreen
    {
        /// <summary>Returns the logged-in User, or null if the person chose to exit.</summary>
        public static User? Login(AuthService auth)
        {
            while (true)
            {
                Console.Clear();
                ConsoleUI.WriteHeading("=========================================");
                ConsoleUI.WriteHeading("   TASK & PROJECT TRACKER - LOGIN");
                ConsoleUI.WriteHeading("=========================================");
                Console.WriteLine("1) Admin");
                Console.WriteLine("2) Project Manager");
                Console.WriteLine("3) Member");
                Console.WriteLine("0) Exit");
                Console.Write("Select your role: ");
                string? roleChoice = Console.ReadLine();

                if (roleChoice == "0") return null;

                UserRole? role = roleChoice switch
                {
                    "1" => UserRole.Admin,
                    "2" => UserRole.Manager,
                    "3" => UserRole.Member,
                    _ => null
                };

                if (role is null)
                {
                    ConsoleUI.WriteError("Invalid choice. Please enter 1, 2, 3, or 0 to exit.");
                    Pause();
                    continue;
                }

                Console.Write("Username: ");
                string username = Console.ReadLine() ?? string.Empty;
                string password = ConsoleUI.ReadMaskedPassword("Password: ");

                var user = auth.Login(role.Value, username, password);
                if (user is not null)
                {
                    ConsoleUI.WriteSuccess($"Welcome, {user.Username}! Logged in as {user.Role}.");
                    Pause();
                    return user;
                }

                ConsoleUI.WriteError("Invalid username or password for that role. Please try again.");
                Pause();
            }
        }

        private static void Pause()
        {
            Console.WriteLine("Press Enter to continue...");
            Console.ReadLine();
        }
    }
}
