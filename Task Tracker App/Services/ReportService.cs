using System.Text;
using TaskTracker.App.Interfaces;
using TaskTracker.App.Models;

namespace TaskTracker.App.Services
{
    /// <summary>Builds and writes the overdue/upcoming report file requested in the brief.</summary>
    public class ReportService
    {
        private readonly IAppLogger _logger;

        public ReportService(IAppLogger logger)
        {
            _logger = logger;
        }

        public void ExportReport(string filePath, List<TaskItem> overdue, List<TaskItem> upcoming)
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("TASK TRACKER REPORT");
                sb.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                sb.AppendLine(new string('=', 60));
                sb.AppendLine();

                sb.AppendLine($"OVERDUE TASKS ({overdue.Count})");
                sb.AppendLine(new string('-', 60));
                if (overdue.Count == 0) sb.AppendLine("None.");
                foreach (var t in overdue) sb.AppendLine(t.GetSummary());
                sb.AppendLine();

                sb.AppendLine($"UPCOMING TASKS - next 7 days ({upcoming.Count})");
                sb.AppendLine(new string('-', 60));
                if (upcoming.Count == 0) sb.AppendLine("None.");
                foreach (var t in upcoming) sb.AppendLine(t.GetSummary());

                File.WriteAllText(filePath, sb.ToString());
                _logger.Log($"Report exported to '{filePath}'.");
            }
            catch (IOException ex)
            {
                _logger.Log($"ERROR: Could not export report: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Exports all tasks as CSV - a second, structured data format alongside the
        /// plain-text report above (the brief's submission requirements mention CSV
        /// reports as one of the expected data file types).
        /// </summary>
        public void ExportCsv(string filePath, List<TaskItem> tasks)
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("Id,Title,Description,DueDate,Priority,Status,AssignedTo,CreatedDate");

                foreach (var t in tasks)
                {
                    sb.AppendLine(string.Join(",",
                        Escape(t.Id),
                        Escape(t.Title),
                        Escape(t.Description),
                        t.DueDate.ToString("yyyy-MM-dd"),
                        t.Priority,
                        t.Status,
                        Escape(t.AssignedTo),
                        t.CreatedDate.ToString("yyyy-MM-dd HH:mm:ss")));
                }

                File.WriteAllText(filePath, sb.ToString());
                _logger.Log($"CSV export written to '{filePath}'.");
            }
            catch (IOException ex)
            {
                _logger.Log($"ERROR: Could not export CSV: {ex.Message}");
                throw;
            }
        }

        private static string Escape(string value)
        {
            if (value.Contains(',') || value.Contains('"'))
                return $"\"{value.Replace("\"", "\"\"")}\"";
            return value;
        }
    }
}
