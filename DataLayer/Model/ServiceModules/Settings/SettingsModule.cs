using DataLayer.Components;
using Discord.WebSocket;
using System.Text;
using System.Text.Json.Serialization;

namespace DataLayer.Model.ServiceModules.Settings;

public sealed class SettingsModule
{
    public TimeSpan ServerTimeOffset { get; set; }

    #region Logging
    public const int MinimumLoggingIntervalHours = 3;
    private int loggingIntervalHours = MinimumLoggingIntervalHours;

    public ulong LoggingChannelID { get; set; }

    public DateTime NextLoggingTime { get; set; } = DateTime.MinValue;

    public int LoggingIntervalHours
    {
        get => loggingIntervalHours;
        set => loggingIntervalHours = Math.Min(MinimumLoggingIntervalHours, value);
    }

    public bool LoggingEnabled { get; set; }

    [JsonInclude]
    private StringBuilder LogBuilder { get; set; } = new();

    private SemaphoreSlim LoggingSemaphore { get; } = new(1, 1);

    [JsonIgnore]
    public DateTimeOffset ServerDateTimeOffset => DateTimeOffset.UtcNow.Add(ServerTimeOffset);

    public bool CanPostLogMessages(out string reason)
    {
        if (!LoggingEnabled)
        {
            reason = "logging is disabled";
            return false;
        }

        if (LoggingChannelID == 0)
        {
            reason = "the logging channel isn't set";
            return false;
        }

        reason = string.Empty;
        return true;
    }

    public bool CanPostLogMessagesNow()
    {
        if (!LoggingEnabled) return false;
        if (LoggingChannelID == 0) return false;
        return DateTime.UtcNow > NextLoggingTime;
    }

    public void AppendLogMessage(ReadOnlySpan<char> message)
    {
        if (message.IsEmpty) return;

        LoggingSemaphore.Wait();
        try
        {
            LogBuilder.Append(ServerDateTimeOffset.ToDiscordString(TimeFormat.ShortDateTime));
            LogBuilder.Append(": ");

            LogBuilder.Append(message);
            if (message[^1] == '\n') return;

            LogBuilder.Append('\n');
        }
        finally { LoggingSemaphore.Release(); }
    }

    public async Task<bool> TryPostMessages(SocketGuild guild)
    {
        if (!CanPostLogMessagesNow()) return false;

        await PostMessages(guild).ConfigureAwait(false);

        NextLoggingTime = DateTime.UtcNow.AddHours(LoggingIntervalHours);

        return true;
    }

    public async Task PostMessages(SocketGuild guild)
    {
        await LoggingSemaphore.WaitAsync();
        try
        {
            if (LogBuilder.Length == 0) return;

            SocketTextChannel socketTextChannel = guild.GetTextChannel(LoggingChannelID);
            await socketTextChannel.SendMessageAsync(LogBuilder.ToString());
            LogBuilder.Clear();
        }
        finally { LoggingSemaphore.Release(); }
    }
    #endregion
}
