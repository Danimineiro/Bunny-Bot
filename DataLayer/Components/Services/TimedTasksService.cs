using Discord;

namespace DataLayer.Components.Services;

public class TimedTasksService : ITimedTasksService, IAsyncDisposable, IDisposable
{
    private const string LogSection = "TimedTasks";

    private static SemaphoreSlim Semaphore { get; } = new(1, 1);
    private Timer Timer { get; }

    private IDiscordClientLogger Logger { get; }

    private static TimedTask[] timedTasks = [];

    public TimedTasksService(IDiscordClientLogger logger)
    {
        Logger = logger;
        Timer = new(TimerCallBackMethod);
        Timer.Change(new TimeSpan(0, 0, 30), new TimeSpan(0, 0, 30));
    }

    public async Task RegisterTimedTasks(List<TimedTask> timedTasksList)
    {
        await Semaphore.WaitAsync();

        try
        {
            timedTasks = [.. timedTasks.Concat(timedTasksList)];

            foreach (TimedTask timedTask in timedTasks)
            {
                await Logger.LogInformation($"Registered a timed Task {timedTask.Name}, interval of: {timedTask.Interval}.", LogSection).ConfigureAwait(false);
            }
        }
        finally
        {
            Semaphore.Release();
        }
    }

    private async void TimerCallBackMethod(object? _)
    {
        if (!await DiscordDbContext.DbContextSemaphore.WaitAsync(-1)) return;

        try
        {
            TimeSpan currentTime = TimeSpan.FromTicks(DateTimeOffset.Now.Ticks);
            for (int index = 0; index < timedTasks.Length; index++)
            {
                TimedTask timedTask = timedTasks[index];
                if (currentTime <= timedTask.NextTrigger) continue;
                timedTask.NextTrigger += timedTask.Interval;

                try
                {
                    await timedTask.Task.Invoke().ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    await Logger.Log($"{timedTask.Name} failed.", LogSeverity.Critical, ex, LogSection);
                }
            }
        }
        catch (Exception ex)
        {
            await Logger.Log("The timed tasks execution failed catastrophically.", LogSeverity.Critical, ex, LogSection);
        }
        finally
        {
            DiscordDbContext.DbContextSemaphore.Release();
        }
    }

    public ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        return Timer.DisposeAsync();
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);
        Timer.Dispose();
    }
}
