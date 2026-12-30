using TaskTracker.App.Interfaces;
using TaskTracker.App.Services;
using TaskTracker.App.UI;

// Program.cs is kept minimal: it only wires up dependencies and runs the
// login -> menu -> logout loop. All real logic lives in Services/ and UI/.

IAppLogger logger = FileLogger.GetInstance("logs.txt");

ITaskRepository taskRepository = new JsonTaskRepository("tasks.json", logger);
var taskService = new TaskService(taskRepository, logger);
var reportService = new ReportService(logger);

IUserRepository userRepository = new JsonUserRepository("users.json", logger);
var authService = new AuthService(userRepository, logger);

while (true)
{
    var currentUser = LoginScreen.Login(authService);
    if (currentUser is null) break; // chose Exit at the login screen

    var menu = new ConsoleMenu(taskService, reportService, logger, authService, currentUser);
    menu.Run(); // returns to here when the person logs out
}

Console.WriteLine("Goodbye!");
