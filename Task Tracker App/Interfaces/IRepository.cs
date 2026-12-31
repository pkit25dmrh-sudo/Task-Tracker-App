namespace TaskTracker.App.Interfaces
{
    /// <summary>
    /// Generic repository contract. Demonstrates use of generics (Task 2 requirement).
    /// ITaskRepository below specialises this for TaskItem.
    /// </summary>
    public interface IRepository<T>
    {
        List<T> LoadAll();
        void SaveAll(List<T> items);
    }
}
