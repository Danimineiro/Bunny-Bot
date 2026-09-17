using DataLayer.Utils;
using Discord;
using Discord.WebSocket;
using System.Runtime.CompilerServices;
using System.Text;

namespace DataLayer.Components.Services;

public sealed class DiscordClientLogger : IDiscordClientLogger, IServiceInitializable
{
    private string CurrentLogFilePath { get; }

    private static SemaphoreSlim LoggingSemaphore { get; } = new(1, 1);

    public DiscordClientLogger(DiscordSocketClient client) : this()
    {
        client.Log += Log;
    }

    public DiscordClientLogger()
    {
        DateTime startTime = DateTime.UtcNow;

        CurrentLogFilePath = $"{FolderHelper.LogFolder}/{startTime:dd-MM-yy}_{startTime:hh-mm-ss}.log";
        Directory.CreateDirectory(FolderHelper.LogFolder);
        using FileStream stream = File.Create(CurrentLogFilePath);
    }

    public async Task Log(LogMessage message)
    {
#if !DEBUG
        if (message.Severity == LogSeverity.Debug) return;
#endif

        await LoggingSemaphore.WaitAsync().ConfigureAwait(false);
        try
        {
            await File.AppendAllTextAsync(CurrentLogFilePath, message.ToString() + '\n').ConfigureAwait(false);
            await Console.Out.WriteLineAsync(message.ToString()).ConfigureAwait(false);
        }
        finally
        {
            LoggingSemaphore.Release();
        }
    }

    public async Task Log(StringBuilder logBuilder, [CallerFilePath] string source = "", LogSeverity logSeverity = LogSeverity.Info, Exception? ex = null)
    {
        string logString = logBuilder.ToString();
        string[] entries = logString.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        for (int index = 0; index < entries.Length; index++)
        {
            LogMessage message = new(logSeverity, source, entries[index], ex);
            await Console.Out.WriteLineAsync(message.ToString());
        }

        await LoggingSemaphore.WaitAsync().ConfigureAwait(false);
        try
        {
            await File.AppendAllTextAsync(CurrentLogFilePath, logString + '\n');
        }
        finally
        {
            LoggingSemaphore.Release();
        }
    }
}
