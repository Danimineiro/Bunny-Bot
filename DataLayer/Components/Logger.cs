using Discord;
using System.Runtime.CompilerServices;

namespace DataLayer.Components;

public sealed class Logger
{
    private DateTime InitTime { get; }

    public static Logger Instance { get; } = new();

    public string CurrentLogFilePath { get; }

    public Logger()
    {
        InitTime = DateTime.UtcNow;
        CurrentLogFilePath = $"{Folders.LogFolder}/{InitTime:dd-MM-yy}_{InitTime:hh-mm-ss}.log";
        Directory.CreateDirectory(Folders.LogFolder);
        using FileStream stream = File.Create(CurrentLogFilePath);
    }

    public static Task Log(LogMessage message)
    {
        Task[] tasks;

        lock(Instance)
        {
            tasks = 
            [
                File.AppendAllTextAsync(Instance.CurrentLogFilePath, message.ToString() + '\n'),
                Console.Out.WriteLineAsync(message.ToString())
            ];
        }

        return Task.WhenAll(tasks);
    }

    public async static Task Log(string message, LogSeverity logSeverity = LogSeverity.Info, Exception? ex = null, [CallerFilePath] string source = "")
    {
        int lastSlash = source.LastIndexOf('\\') + 1;
        source = source[lastSlash..];
        await Log(new(logSeverity, source, message, ex));
    }
}
