using Discord;
using Discord.Rest;
using System.Runtime.CompilerServices;
using System.Text;

namespace DataLayer.Components;
public interface IDiscordClientLogger
{
    public Task Log(LogMessage message);

    public Task Log(StringBuilder logBuilder, [CallerFilePath] string source = "", LogSeverity logSeverity = LogSeverity.Info, Exception? ex = null);

    public async Task LogInformation(string message, string source) => await Log(message, LogSeverity.Info, null, source);
    public async Task LogWarning(string message, string source) => await Log(message, LogSeverity.Warning, null, source);

    public async Task Log(string message, LogSeverity logSeverity = LogSeverity.Info, Exception? ex = null, [CallerFilePath] string source = "")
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
