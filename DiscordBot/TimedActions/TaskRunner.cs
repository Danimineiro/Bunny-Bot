namespace DiscordBot.TimedActions;

[AttributeUsage(AttributeTargets.Method)]
public class TaskRunner(int days = 0, int hours = 0, int minutes = 0, int seconds = 0) : Attribute
{
    public readonly TimeSpan time = new(days, hours, minutes, seconds);
}
