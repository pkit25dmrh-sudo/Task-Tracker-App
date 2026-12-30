using TaskTracker.App.Interfaces;
using TaskTracker.App.Models;

namespace TaskTracker.App.Services.SortStrategies
{
    /// <summary>
    /// Manual algorithm implementation (insertion sort), as required by the brief:
    /// "basic manual implementation". Sorts ascending by due date.
    /// </summary>
    public class SortByDueDateStrategy : ISortStrategy
    {
        public string Name => "Due Date - ascending (manual insertion sort)";

        public List<TaskItem> Sort(List<TaskItem> tasks)
        {
            var list = new List<TaskItem>(tasks); // work on a copy - don't mutate caller's list

            for (int i = 1; i < list.Count; i++)
            {
                TaskItem key = list[i];
                int j = i - 1;

                while (j >= 0 && list[j].DueDate > key.DueDate)
                {
                    list[j + 1] = list[j];
                    j--;
                }
                list[j + 1] = key;
            }

            return list;
        }
    }
}
