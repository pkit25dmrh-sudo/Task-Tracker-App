using TaskTracker.App.Exceptions;
using TaskTracker.App.Interfaces;
using TaskTracker.App.Models;

namespace TaskTracker.App.Services
{
    /// <summary>
    /// Core business logic for managing tasks. Deliberately uses several
    /// different collection types, each because it's the right fit for a
    /// specific feature - not just List everywhere:
    ///   - List&lt;TaskItem&gt;         : the master ordered collection of all tasks
    ///   - Dictionary&lt;string,T&gt;    : O(1) average-case lookup by ID
    ///   - Stack&lt;TaskItem&gt;         : "undo last delete" (LIFO - last deleted, first restored)
    ///   - Queue&lt;TaskItem&gt;         : "recently completed" feed (FIFO - oldest drops off first)
    ///   - HashSet&lt;string&gt;         : distinct assignees, with no duplicates
    /// </summary>
    public class TaskService
    {
        private readonly ITaskRepository _repository;
        private readonly IAppLogger _logger;
        private List<TaskItem> _tasks;

        private readonly Dictionary<string, TaskItem> _taskById;
        private readonly Stack<TaskItem> _recentlyDeleted = new();
        private readonly Queue<TaskItem> _recentlyCompleted = new();
        private const int RecentlyCompletedCapacity = 5;

        public TaskService(ITaskRepository repository, IAppLogger logger)
        {
            _repository = repository;
            _logger = logger;
            _tasks = _repository.LoadAll();
            _taskById = _tasks.ToDictionary(t => t.Id, StringComparer.OrdinalIgnoreCase);
        }

        public IReadOnlyList<TaskItem> GetAll() => _tasks.AsReadOnly();

        public void AddTask(TaskItem task)
        {
            if (_taskById.ContainsKey(task.Id))
            {
                throw new DuplicateTaskIdException($"A task with ID '{task.Id}' already exists.");
            }

            _tasks.Add(task);
            _taskById[task.Id] = task;
            _repository.SaveAll(_tasks);
            _logger.Log($"Task created: {task.Id} - '{task.Title}' (Priority: {task.Priority}, Due: {task.DueDate:yyyy-MM-dd})");
        }

        public void UpdateStatus(string id, TaskStatusType newStatus)
        {
            var task = FindByIdLinear(id)
                ?? throw new TaskNotFoundException($"No task found with ID '{id}'.");

            var oldStatus = task.Status;
            task.Status = newStatus;
            _repository.SaveAll(_tasks);
            _logger.Log($"Task {id} status changed: {oldStatus} -> {newStatus}");

            if (newStatus == TaskStatusType.Done)
            {
                _recentlyCompleted.Enqueue(task);
                while (_recentlyCompleted.Count > RecentlyCompletedCapacity)
                    _recentlyCompleted.Dequeue();
            }
        }

        /// <summary>Reassigns a task to a different team member (used by the Team feature).</summary>
        public void AssignTask(string id, string assignee)
        {
            var task = FindByIdLinear(id)
                ?? throw new TaskNotFoundException($"No task found with ID '{id}'.");

            var oldAssignee = task.AssignedTo;
            task.AssignedTo = assignee;
            _repository.SaveAll(_tasks);
            _logger.Log($"Task {id} reassigned: '{oldAssignee}' -> '{assignee}'");
        }

        public void DeleteTask(string id)
        {
            var task = FindByIdLinear(id)
                ?? throw new TaskNotFoundException($"No task found with ID '{id}'.");

            _tasks.Remove(task);
            _taskById.Remove(task.Id);
            _recentlyDeleted.Push(task);
            _repository.SaveAll(_tasks);
            _logger.Log($"Task deleted: {id} - '{task.Title}'");
        }

        /// <summary>
        /// Restores the most recently deleted task, if any (Stack = LIFO).
        /// Returns null if there's nothing to undo.
        /// </summary>
        public TaskItem? UndoLastDelete()
        {
            if (_recentlyDeleted.Count == 0) return null;

            var task = _recentlyDeleted.Pop();
            _tasks.Add(task);
            _taskById[task.Id] = task;
            _repository.SaveAll(_tasks);
            _logger.Log($"Undo: restored deleted task {task.Id} - '{task.Title}'");
            return task;
        }

        /// <summary>FIFO feed of the last few tasks marked Done (Queue, capped at 5).</summary>
        public List<TaskItem> GetRecentlyCompleted() => _recentlyCompleted.ToList();

        /// <summary>Distinct assignee names currently in the system (HashSet - no duplicates).</summary>
        public HashSet<string> GetUniqueAssignees()
        {
            return _tasks.Select(t => t.AssignedTo).ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>Linear search - O(n). Walks the list one item at a time.</summary>
        public TaskItem? FindByIdLinear(string id)
        {
            foreach (var t in _tasks)
            {
                if (t.Id.Equals(id, StringComparison.OrdinalIgnoreCase))
                    return t;
            }
            return null;
        }

        /// <summary>Binary search - O(log n). Requires a sorted-by-ID copy, built fresh each call.</summary>
        public TaskItem? FindByIdBinary(string id)
        {
            var sorted = _tasks.OrderBy(t => t.Id, StringComparer.OrdinalIgnoreCase).ToList();
            int low = 0, high = sorted.Count - 1;

            while (low <= high)
            {
                int mid = low + (high - low) / 2;
                int cmp = string.Compare(sorted[mid].Id, id, StringComparison.OrdinalIgnoreCase);

                if (cmp == 0) return sorted[mid];
                if (cmp < 0) low = mid + 1;
                else high = mid - 1;
            }
            return null;
        }

        /// <summary>
        /// Dictionary-based lookup - O(1) average case. Also used internally by
        /// UndoLastDelete and AddTask for fast duplicate/existence checks.
        /// </summary>
        public TaskItem? FindByIdDictionary(string id)
        {
            return _taskById.TryGetValue(id, out var task) ? task : null;
        }

        /// <summary>Linear keyword search across title and description.</summary>
        public List<TaskItem> SearchByKeyword(string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword)) return new List<TaskItem>();

            return _tasks.Where(t =>
                t.Title.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                t.Description.Contains(keyword, StringComparison.OrdinalIgnoreCase)
            ).ToList();
        }

        public List<TaskItem> SortTasks(ISortStrategy strategy)
        {
            _logger.Log($"Tasks sorted using strategy: {strategy.Name}");
            return strategy.Sort(_tasks);
        }

        public List<TaskItem> GetOverdueTasks()
        {
            return _tasks
                .Where(t => t.Status != TaskStatusType.Done && t.DueDate.Date < DateTime.Today)
                .ToList();
        }

        public List<TaskItem> GetUpcomingTasks(int withinDays = 7)
        {
            var cutoff = DateTime.Today.AddDays(withinDays);
            return _tasks
                .Where(t => t.Status != TaskStatusType.Done
                            && t.DueDate.Date >= DateTime.Today
                            && t.DueDate.Date <= cutoff)
                .ToList();
        }

        /// <summary>Aggregated counts for the statistics dashboard feature, via LINQ GroupBy.</summary>
        public TaskStatistics GetStatistics()
        {
            var byStatus = _tasks.GroupBy(t => t.Status).ToDictionary(g => g.Key, g => g.Count());
            var byPriority = _tasks.GroupBy(t => t.Priority).ToDictionary(g => g.Key, g => g.Count());
            int total = _tasks.Count;
            int done = byStatus.TryGetValue(TaskStatusType.Done, out var doneCount) ? doneCount : 0;
            double percentComplete = total == 0 ? 0 : done * 100.0 / total;

            return new TaskStatistics(total, byStatus, byPriority, percentComplete);
        }
    }
}
