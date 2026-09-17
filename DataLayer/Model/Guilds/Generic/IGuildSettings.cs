using DataLayer.Model.Guilds;
using Discord.WebSocket;

namespace DataLayer.Model.Guilds.Generic;

public interface IGuildSettings
{
    string AccumulatedLogMessages { get; }
    DiscordGuild Guild { get; }
    DateTime LastLoggingTime { get; }
    ulong? LoggingChannelId { get; }
    bool LoggingEnabled { get; }
    int LoggingIntervalHours { get;  }
    DateTime NextLoggingTime { get; }
    DateTimeOffset ServerDateTimeOffset { get; }
    TimeSpan ServerTimeOffset { get; }

    void AppendLogMessage(ReadOnlySpan<char> message);
    bool CanPostLogMessages(out string reason);
    bool CanPostLogMessagesNow();
    Task PostMessages(SocketGuild guild);
    Task<bool> TryPostMessages(SocketGuild guild);
}
