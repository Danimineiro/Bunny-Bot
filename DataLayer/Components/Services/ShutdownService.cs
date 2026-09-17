namespace DataLayer.Components.Services;

public class ShutdownService(IDiscordClientLogger logger) : IShutdownService
{
    private IDiscordClientLogger Logger { get; } = logger;
    private TaskCompletionSource Source { get; } = new TaskCompletionSource();

    public Task ShutdownTask => Source.Task;

    public async Task Shutdown()
    {
        await Logger.LogInformation("Shutting down everything...", "Shutdown");
        Source.SetResult();
    }
}
