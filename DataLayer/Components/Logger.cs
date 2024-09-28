using Discord;
using System.Runtime.CompilerServices;
using System.Text;

namespace DataLayer.Components;

public sealed class Logger
{
    private DateTime InitTime { get; }

    public static Logger Instance { get; } = new();

    public string CurrentLogFilePath { get; }

    private static SemaphoreSlim LoggingSemaphore { get; } = new(1, 1);

    public Logger()
    {
        InitTime = DateTime.UtcNow;
        CurrentLogFilePath = $"{Folders.LogFolder}/{InitTime:dd-MM-yy}_{InitTime:hh-mm-ss}.log";
        Directory.CreateDirectory(Folders.LogFolder);
        using FileStream stream = File.Create(CurrentLogFilePath);
    }

    public static async Task Log(LogMessage message)
    {
        await LoggingSemaphore.WaitAsync();
        try
        {
            await File.AppendAllTextAsync(Instance.CurrentLogFilePath, message.ToString() + '\n');
            await Console.Out.WriteLineAsync(message.ToString());
        }
        finally
        {
            LoggingSemaphore.Release();
        }
    }

    public async static Task Log(StringBuilder logBuilder, [CallerFilePath] string source = "", LogSeverity logSeverity = LogSeverity.Info, Exception? ex = null)
    {
        string logString = logBuilder.ToString();
        string[] entries = logString.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        for (int index = 0; index < entries.Length; index++)
        {
            LogMessage message = new(logSeverity, source, entries[index], ex);
            await Console.Out.WriteLineAsync(message.ToString());
        }

        await File.AppendAllTextAsync(Instance.CurrentLogFilePath, logString + '\n');
    }

    public async static Task Log(string message, LogSeverity logSeverity = LogSeverity.Info, Exception? ex = null, [CallerFilePath] string source = "")
    {
        ExtractSource(ref source);

        await Log(new(logSeverity, source, message, ex)).ConfigureAwait(false);
    }

    private static void ExtractSource(ref string source)
    {
        int lastSlash = source.LastIndexOf('\\') + 1;
        if (lastSlash > 0) source = source[lastSlash..];
    }
}
