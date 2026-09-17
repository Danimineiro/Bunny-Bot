namespace DataLayer.Components.Services;

public interface ITimedTasksService
{
    Task RegisterTimedTasks(List<TimedTask> timedTasksList);
}

public class TimedTask(string name, TimeSpan nextTrigger, TimeSpan interval, Func<Task> task)
{
    public string Name { get; } = name;
    public TimeSpan NextTrigger { get; set; } = nextTrigger;
    public TimeSpan Interval { get; set; } = interval;
    public Func<Task> Task { get; } = task;
}
