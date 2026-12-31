using TaskTracker.App.Exceptions;
using TaskTracker.App.Interfaces;
using TaskTracker.App.Models;
using TaskTracker.App.Services;
using TaskTracker.App.Services.SortStrategies;

namespace TaskTracker.App.UI
{
    /// <summary>
    /// Handles all console I/O. The menu a person sees is built dynamically
    /// and filtered by their Role (see BuildMenuOptions) - Admin, Manager and
    /// Member genuinely see different option lists, not the same list with
    /// some buttons disabled.
    ///
    /// Permission summary:
    ///   Admin   - everything, including Delete Task, Undo Delete, and
    ///             adding/removing team members.
    ///   Manager - everything EXCEPT Delete Task, Undo Delete, and managing
    ///             team member accounts. Can still add/assign tasks.
    ///   Member  - view-and-update only: can see tasks/team/dashboard and
    ///             update task status, but cannot add tasks, assign tasks,
    ///             delete anything, or manage team member accounts.
    /// </summary>
    public class ConsoleMenu
    {
        private readonly TaskService _taskService;
        private readonly ReportService _reportService;
        private readonly IAppLogger _logger;
        private readonly AuthService _authService;
        private readonly User _currentUser;
        private readonly IAssigneeNotifier _notifier = new ConsoleAssigneeNotifier();
        private readonly List<MenuOption> _visibleOptions;

        private static readonly UserRole[] AllRoles = { UserRole.Admin, UserRole.Manager, UserRole.Member };
        private static readonly UserRole[] AdminManager = { UserRole.Admin, UserRole.Manager };
        private static readonly UserRole[] AdminOnly = { UserRole.Admin };

        private record MenuOption(string Label, Action Action, UserRole[] AllowedRoles);

        public ConsoleMenu(TaskService taskService, ReportService reportService, IAppLogger logger,
            AuthService authService, User currentUser)
        {
            _taskService = taskService;
            _reportService = reportService;
            _logger = logger;
            _authService = authService;
            _currentUser = currentUser;

            _visibleOptions = BuildMenuOptions()
                .Where(o => o.AllowedRoles.Contains(currentUser.Role))
                .ToList();
        }

        private List<MenuOption> BuildMenuOptions() => new()
        {
            new("View dashboard", ViewDashboard, AllRoles),
            new("View all tasks", ViewAllTasks, AllRoles),
            new("Update task status", UpdateTaskStatus, AllRoles),
            new("Search tasks", SearchMenu, AllRoles),
            new("Sort tasks", SortMenu, AllRoles),
            new("View overdue / upcoming tasks", ViewOverdueAndUpcoming, AllRoles),
            new("View team", ViewTeam, AllRoles),
            new("View task statistics", ViewStatistics, AllRoles),
            new("Add new task", AddTask, AdminManager),
            new("Assign task to team member", AssignTaskToMember, AdminManager),
            new("Export report (TXT + CSV)", ExportReport, AdminManager),
            new("View recently completed tasks", ViewRecentlyCompleted, AdminManager),
            new("Delete task", DeleteTask, AdminOnly),
            new("Undo last delete", UndoLastDelete, AdminOnly),
            new("Add team member", AddTeamMember, AdminOnly),
            new("Remove team member", RemoveTeamMember, AdminOnly),
        };

        public void Run()
        {
            bool running = true;
            while (running)
            {
                PrintMenu();
                string? choice = Console.ReadLine();

                if (choice == "0")
                {
                    running = false;
                    break;
                }

                try
                {
                    if (int.TryParse(choice, out int index) && index >= 1 && index <= _visibleOptions.Count)
                    {
                        _visibleOptions[index - 1].Action();
                    }
                    else
                    {
                        ConsoleUI.WriteError("Invalid option. Please choose a number from the menu.");
                    }
                }
                catch (TaskNotFoundException ex) { ConsoleUI.WriteError($"Error: {ex.Message}"); }
                catch (DuplicateTaskIdException ex) { ConsoleUI.WriteError($"Error: {ex.Message}"); }
                catch (DuplicateUsernameException ex) { ConsoleUI.WriteError($"Error: {ex.Message}"); }
                catch (InvalidTaskDataException ex) { ConsoleUI.WriteError($"Error: {ex.Message}"); }
                catch (Exception ex)
                {
                    _logger.Log($"UNEXPECTED ERROR: {ex}");
                    ConsoleUI.WriteError("An unexpected error occurred. It has been logged.");
                }

                Console.WriteLine("\nPress Enter to continue...");
                Console.ReadLine();
            }

            Console.WriteLine($"Logged out. Goodbye, {_currentUser.Username}!");
        }

        private void PrintMenu()
        {
            Console.Clear();
            ConsoleUI.WriteHeading("=========================================");
            ConsoleUI.WriteHeading($"   TASK & PROJECT TRACKER  -  {_currentUser.Username} ({_currentUser.Role})");
            ConsoleUI.WriteHeading("=========================================");

            for (int i = 0; i < _visibleOptions.Count; i++)
                Console.WriteLine($"{i + 1,2}. {_visibleOptions[i].Label}");

            Console.WriteLine(" 0. Logout");
            Console.Write("Choose an option: ");
        }

        // ---------------------------------------------------------------
        // Dashboard & Team (new, role-based)
        // ---------------------------------------------------------------

        private void ViewDashboard()
        {
            var stats = _taskService.GetStatistics();
            int pending = stats.ByStatus.GetValueOrDefault(TaskStatusType.ToDo);
            int doing = stats.ByStatus.GetValueOrDefault(TaskStatusType.InProgress);
            int done = stats.ByStatus.GetValueOrDefault(TaskStatusType.Done);

            ConsoleUI.WriteHeading("--- Dashboard ---");
            ConsoleUI.WriteWarning($"Pending (To Do)    : {pending}");
            ConsoleUI.WriteInfo($"Doing (In Progress): {doing}");
            ConsoleUI.WriteSuccess($"Done               : {done}");
        }

        private void ViewTeam()
        {
            var team = _authService.GetTeam();

            if (_currentUser.Role == UserRole.Admin || _currentUser.Role == UserRole.Manager)
                ConsoleUI.WriteInfo($"Total team members: {team.Count}");
            else
                ConsoleUI.WriteInfo("Your team:");

            if (team.Count == 0)
            {
                Console.WriteLine("No team members yet.");
                return;
            }

            foreach (var member in team)
                Console.WriteLine($" - {member.Username} ({member.Role})");
        }

        private void AssignTaskToMember()
        {
            TaskItem? task = ReadExistingTaskOrCancel("Task ID to assign (or 0 to cancel): ");
            if (task is null) return;

            var team = _authService.GetTeam();
            if (team.Count == 0)
            {
                ConsoleUI.WriteInfo("No team members to assign to yet. Add one first.");
                return;
            }

            ConsoleUI.WriteHeading("Team members:");
            foreach (var m in team) Console.WriteLine($" - {m.Username} ({m.Role})");

            string assignee;
            while (true)
            {
                Console.Write("Assign to username (or 0 to cancel): ");
                assignee = Console.ReadLine() ?? string.Empty;

                if (assignee == "0")
                {
                    ConsoleUI.WriteInfo("Cancelled.");
                    return;
                }

                if (team.Any(m => m.Username.Equals(assignee, StringComparison.OrdinalIgnoreCase))) break;

                ConsoleUI.WriteError("That username isn't a team member. Please check and try again.");
            }

            _taskService.AssignTask(task.Id, assignee);
            ConsoleUI.WriteSuccess($"Task '{task.Title}' assigned to {assignee}.");
        }

        private void AddTeamMember()
        {
            string username = ReadRequiredText("New username: ");
            while (_authService.UsernameExists(username))
            {
                ConsoleUI.WriteError("That username already exists. Please choose another.");
                username = ReadRequiredText("New username: ");
            }

            string password = ConsoleUI.ReadMaskedPassword("Password for new account: ");

            UserRole? role;
            while (true)
            {
                Console.WriteLine("Role: 1) Manager  2) Member");
                Console.Write("Choose: ");
                string? roleChoice = Console.ReadLine();

                role = roleChoice switch
                {
                    "1" => UserRole.Manager,
                    "2" => UserRole.Member,
                    _ => null
                };

                if (role is not null) break;
                ConsoleUI.WriteError("Invalid choice. Please enter 1 or 2.");
            }

            _authService.AddUser(new User { Username = username, Password = password, Role = role.Value });
            ConsoleUI.WriteSuccess($"Team member '{username}' added as {role.Value}.");
        }

        private void RemoveTeamMember()
        {
            Console.Write("Username to remove (or 0 to cancel): ");
            string username = Console.ReadLine() ?? string.Empty;

            if (username == "0")
            {
                ConsoleUI.WriteInfo("Cancelled.");
                return;
            }

            Console.Write($"Remove '{username}'? This cannot be undone. (y/n): ");
            string? confirm = Console.ReadLine();
            if (!string.Equals(confirm, "y", StringComparison.OrdinalIgnoreCase))
            {
                ConsoleUI.WriteInfo("Cancelled.");
                return;
            }

            bool removed = _authService.RemoveUser(username);
            if (removed) ConsoleUI.WriteSuccess($"Team member '{username}' removed.");
            else ConsoleUI.WriteError($"No team member found with username '{username}'.");
        }

        // ---------------------------------------------------------------
        // Core task operations
        // ---------------------------------------------------------------

        private void AddTask()
        {
            string? title = ReadRequiredText("Title (or 0 to cancel): ");
            if (title is null) { ConsoleUI.WriteInfo("Cancelled."); return; }

            Console.Write("Description (or 0 to cancel): ");
            string? description = Console.ReadLine();
            if (description == "0") { ConsoleUI.WriteInfo("Cancelled."); return; }
            description ??= string.Empty;

            DateTime? dueDate = ReadFutureDate("Due date (yyyy-MM-dd, or 0 to cancel): ");
            if (dueDate is null) { ConsoleUI.WriteInfo("Cancelled."); return; }

            TaskPriority? priority = ReadPriority();
            if (priority is null) { ConsoleUI.WriteInfo("Cancelled."); return; }

            Console.Write("Assigned to (blank for 'Unassigned', or 0 to cancel): ");
            string? assignedTo = Console.ReadLine();
            if (assignedTo == "0") { ConsoleUI.WriteInfo("Cancelled."); return; }
            assignedTo ??= string.Empty;

            TaskItem task = TaskItemFactory.Create(title, description, dueDate.Value, priority.Value, assignedTo);

            int attempts = 0;
            while (true)
            {
                try
                {
                    _taskService.AddTask(task);
                    break;
                }
                catch (DuplicateTaskIdException) when (attempts < 5)
                {
                    attempts++;
                    task.Id = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
                }
            }

            ConsoleUI.WriteSuccess($"Task added successfully with ID: {task.Id}");
        }

        private void ViewAllTasks()
        {
            var tasks = _taskService.GetAll();
            if (tasks.Count == 0)
            {
                ConsoleUI.WriteInfo("No tasks found.");
                return;
            }

            foreach (var t in tasks)
                Console.WriteLine(t.GetSummary());
        }

        private void UpdateTaskStatus()
        {
            TaskItem? task = ReadExistingTaskOrCancel("Task ID (or 0 to cancel): ");
            if (task is null) return;

            TaskStatusType? status = ReadStatusOrCancel();
            if (status is null) return;

            _taskService.UpdateStatus(task.Id, status.Value);
            ConsoleUI.WriteSuccess("Status updated.");
        }

        private void DeleteTask()
        {
            TaskItem? task = ReadExistingTaskOrCancel("Task ID to delete (or 0 to cancel): ");
            if (task is null) return;

            Console.Write($"Delete '{task.Title}' ({task.Id})? This can be undone with 'Undo last delete'. (y/n): ");
            string? confirm = Console.ReadLine();
            if (!string.Equals(confirm, "y", StringComparison.OrdinalIgnoreCase))
            {
                ConsoleUI.WriteInfo("Cancelled.");
                return;
            }

            _taskService.DeleteTask(task.Id);
            ConsoleUI.WriteSuccess("Task deleted. (Use 'Undo last delete' to restore it if needed.)");
        }

        private void SearchMenu()
        {
            Console.WriteLine("1. Search by keyword (title/description) - linear search");
            Console.WriteLine("2. Search by exact Task ID - binary search");
            Console.Write("Choose: ");
            string? choice = Console.ReadLine();

            if (choice == "1")
            {
                Console.Write("Keyword: ");
                string keyword = Console.ReadLine() ?? string.Empty;
                var results = _taskService.SearchByKeyword(keyword);

                if (results.Count == 0) ConsoleUI.WriteInfo("No matching tasks found.");
                else foreach (var t in results) Console.WriteLine(t.GetSummary());
            }
            else if (choice == "2")
            {
                Console.Write("Task ID: ");
                string id = Console.ReadLine() ?? string.Empty;
                var result = _taskService.FindByIdBinary(id);

                if (result is null) ConsoleUI.WriteInfo("No task found with that ID.");
                else Console.WriteLine(result.GetSummary());
            }
            else
            {
                ConsoleUI.WriteError("Invalid option.");
            }
        }

        private void SortMenu()
        {
            Console.WriteLine("1. By due date (manual insertion sort)");
            Console.WriteLine("2. By priority (built-in LINQ sort)");
            Console.Write("Choose: ");
            string? choice = Console.ReadLine();

            ISortStrategy? strategy = choice switch
            {
                "1" => new SortByDueDateStrategy(),
                "2" => new SortByPriorityStrategy(),
                _ => null
            };

            if (strategy is null)
            {
                ConsoleUI.WriteError("Invalid sort option.");
                return;
            }

            var sorted = _taskService.SortTasks(strategy);
            if (sorted.Count == 0) ConsoleUI.WriteInfo("No tasks to sort.");
            else foreach (var t in sorted) Console.WriteLine(t.GetSummary());
        }

        private void ViewOverdueAndUpcoming()
        {
            var overdue = _taskService.GetOverdueTasks();
            var upcoming = _taskService.GetUpcomingTasks();

            ConsoleUI.WriteHeading($"--- Overdue ({overdue.Count}) ---");
            if (overdue.Count == 0) ConsoleUI.WriteInfo("None.");
            foreach (var t in overdue) _notifier.NotifyOverdue(t);

            Console.WriteLine();
            ConsoleUI.WriteHeading($"--- Upcoming in next 7 days ({upcoming.Count}) ---");
            if (upcoming.Count == 0) ConsoleUI.WriteInfo("None.");
            foreach (var t in upcoming) Console.WriteLine(t.GetSummary());
        }

        private void ExportReport()
        {
            var overdue = _taskService.GetOverdueTasks();
            var upcoming = _taskService.GetUpcomingTasks();
            _reportService.ExportReport("report.txt", overdue, upcoming);
            _reportService.ExportCsv("tasks_export.csv", _taskService.GetAll().ToList());

            ConsoleUI.WriteSuccess("Report exported to report.txt and tasks_export.csv");
        }

        private void UndoLastDelete()
        {
            var restored = _taskService.UndoLastDelete();
            if (restored is null)
            {
                ConsoleUI.WriteInfo("There's nothing to undo.");
                return;
            }

            ConsoleUI.WriteSuccess($"Restored task: {restored.GetSummary()}");
        }

        private void ViewRecentlyCompleted()
        {
            var recent = _taskService.GetRecentlyCompleted();
            if (recent.Count == 0)
            {
                ConsoleUI.WriteInfo("No tasks completed yet this session.");
                return;
            }

            ConsoleUI.WriteHeading("Most recently completed tasks (oldest first):");
            foreach (var t in recent) Console.WriteLine(t.GetSummary());
        }

        private void ViewStatistics()
        {
            var stats = _taskService.GetStatistics();

            ConsoleUI.WriteHeading("--- Task Statistics ---");
            Console.WriteLine($"Total tasks: {stats.Total}");
            Console.WriteLine($"Completion: {stats.PercentComplete:F1}%");

            Console.WriteLine();
            ConsoleUI.WriteHeading("By status:");
            foreach (var kvp in stats.ByStatus)
                Console.WriteLine($"  {kvp.Key}: {kvp.Value}");

            Console.WriteLine();
            ConsoleUI.WriteHeading("By priority:");
            foreach (var kvp in stats.ByPriority)
                Console.WriteLine($"  {kvp.Key}: {kvp.Value}");
        }

        // ---------------------------------------------------------------
        // Input helpers
        // ---------------------------------------------------------------

        private TaskItem? ReadExistingTaskOrCancel(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string id = Console.ReadLine() ?? string.Empty;

                if (id == "0")
                {
                    ConsoleUI.WriteInfo("Cancelled.");
                    return null;
                }

                var task = _taskService.FindByIdLinear(id);
                if (task is not null) return task;

                ConsoleUI.WriteError($"No task found with ID '{id}'. Please check the ID and try again (0 to cancel).");
            }
        }

        private static TaskStatusType? ReadStatusOrCancel()
        {
            while (true)
            {
                Console.WriteLine("New status: 1) To Do  2) In Progress  3) Done  (0 to cancel)");
                Console.Write("Choose: ");
                string? choice = Console.ReadLine();

                switch (choice)
                {
                    case "0": ConsoleUI.WriteInfo("Cancelled."); return null;
                    case "1": return TaskStatusType.ToDo;
                    case "2": return TaskStatusType.InProgress;
                    case "3": return TaskStatusType.Done;
                    default:
                        ConsoleUI.WriteError("Invalid choice. Please enter 1, 2, 3, or 0 to cancel.");
                        break;
                }
            }
        }

        /// <summary>Returns the trimmed text, or null if the user typed 0 to cancel.</summary>
        private static string? ReadRequiredText(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string input = Console.ReadLine() ?? string.Empty;

                if (input.Trim() == "0") return null;
                if (!string.IsNullOrWhiteSpace(input)) return input.Trim();

                ConsoleUI.WriteError("This field cannot be empty. Please try again, or enter 0 to cancel.");
            }
        }

        /// <summary>Returns a valid future date, or null if the user typed 0 to cancel.</summary>
        private static DateTime? ReadFutureDate(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine();

                if (input == "0") return null;

                if (!DateTime.TryParse(input, out DateTime result))
                {
                    ConsoleUI.WriteError("Invalid date format. Please use yyyy-MM-dd (e.g. 2026-12-25), or 0 to cancel.");
                    continue;
                }

                if (result.Date < DateTime.Today)
                {
                    ConsoleUI.WriteError("Due date cannot be in the past. Please enter a future date, or 0 to cancel.");
                    continue;
                }

                return result;
            }
        }

        /// <summary>Returns the chosen priority, or null if the user typed 0 to cancel.</summary>
        private static TaskPriority? ReadPriority()
        {
            while (true)
            {
                Console.WriteLine("Priority: 1) Low  2) Medium  3) High  4) Critical  (0 to cancel)");
                Console.Write("Choose: ");
                string? input = Console.ReadLine();

                switch (input)
                {
                    case "0": return null;
                    case "1": return TaskPriority.Low;
                    case "2": return TaskPriority.Medium;
                    case "3": return TaskPriority.High;
                    case "4": return TaskPriority.Critical;
                    default:
                        ConsoleUI.WriteError("Invalid choice, try again, or enter 0 to cancel.");
                        break;
                }
            }
        }
    }
}
