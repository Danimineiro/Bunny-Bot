namespace DiscordBot.TimedActions;

[AttributeUsage(AttributeTargets.Method)]
public class TaskRunner(string taskName, int days = 0, int hours = 0, int minutes = 0, int seconds = 0, bool runOnStartup = false) : Attribute
{
    public string TaskName { get; init; } = taskName;
    public TimeSpan Time { get; init; } = new(days, hours, minutes, seconds);
    public bool RunAfterStartup { get; init; } = runOnStartup;
}
