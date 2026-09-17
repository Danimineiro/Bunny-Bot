namespace DataLayer.Components.Services;

public interface IShutdownService
{
    public Task Shutdown();

    /// <summary>
    ///     This task is set to be completed, when the bot is supposed to shut down.
    /// </summary>
    public Task ShutdownTask { get; }
}
