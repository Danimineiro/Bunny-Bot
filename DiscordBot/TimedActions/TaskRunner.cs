namespace DiscordBot.TimedActions;

[AttributeUsage(AttributeTargets.Method)]
public class TaskRunner(int days = 0, int hours = 0, int minutes = 0, int seconds = 0, bool runOnStartup = false) : Attribute
{
    public readonly TimeSpan time = new(days, hours, minutes, seconds);
    public readonly bool runOnStartup = runOnStartup;
}
