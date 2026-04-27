using DataLayer.Components;
using Discord.API;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace DataLayer.Model;

[PrimaryKey("GuildId")]
public record GuildSettings : IGuildSettings
{
    public TimeSpan ServerTimeOffset { get; set; }
    [ForeignKey("GuildId")] public required DiscordGuild Guild { get; init; }


    public const int MinimumLoggingIntervalHours = 3;
    public bool LoggingEnabled { get; set; }
    public ulong? LoggingChannelId { get; set; }
    public string AccumulatedLogMessages { get; private set; } = "";

    private int loggingIntervalHours = MinimumLoggingIntervalHours;
    public int LoggingIntervalHours
    {
        get => loggingIntervalHours;
        set => loggingIntervalHours = Math.Min(MinimumLoggingIntervalHours, value);
    }

    public DateTime LastLoggingTime { get; set; } = DateTime.MinValue;
    public DateTime NextLoggingTime => LastLoggingTime + new TimeSpan(LoggingIntervalHours, 0, 0);
    public DateTimeOffset ServerDateTimeOffset => DateTimeOffset.UtcNow.Add(ServerTimeOffset);

    private SemaphoreSlim LoggingSemaphore { get; } = new(1, 1);

    public bool CanPostLogMessages(out string reason)
    {
        if (!LoggingEnabled)
        {
            reason = "logging is disabled";
            return false;
        }

        if (LoggingChannelId is null)
        {
            reason = "the logging channel isn't set";
            return false;
        }

        reason = string.Empty;
        return true;
    }

    public bool CanPostLogMessagesNow()
    {
        if (!CanPostLogMessages(out _)) return false;
        return DateTime.UtcNow > NextLoggingTime;
    }

    public void AppendLogMessage(ReadOnlySpan<char> message)
    {
        if (message.IsEmpty) return;

        LoggingSemaphore.Wait();
        try
        {
            StringBuilder builder = new();

            builder.Append(ServerDateTimeOffset.ToDiscordString(TimeFormat.ShortDateTime));
            builder.Append(": ");

            builder.Append(message);
            if (message[^1] != '\n') builder.Append('\n');

            AccumulatedLogMessages += builder.ToString();
        }
        finally { LoggingSemaphore.Release(); }
    }

    public async Task<bool> TryPostMessages(SocketGuild guild)
    {
        if (!CanPostLogMessagesNow()) return false;

        await PostMessages(guild).ConfigureAwait(false);

        LastLoggingTime = DateTime.UtcNow;

        return true;
    }

    public async Task PostMessages(SocketGuild guild)
    {
        if (LoggingChannelId is not ulong logChannelId) throw new NullReferenceException($"The {nameof(LoggingChannelId)} was not set when trying to post accumulated logmessages for guild of Id: {guild.Id}.");

        await LoggingSemaphore.WaitAsync();
        try
        {
            if (guild.GetTextChannel(logChannelId) is not SocketTextChannel socketTextChannel)
            {
                throw new ApplicationException($"Could not post messages for guild with id {guild.Id}, because the logging channel no longer exists.");
            }
            
            ReadOnlyMemory<char> messageToSend = AccumulatedLogMessages.AsMemory();
            while (messageToSend.Length > 2000)
            {
                await socketTextChannel.SendMessageAsync(messageToSend[..2000].ToString());
                messageToSend = messageToSend[2000..];
            }

            if (messageToSend.TrimStart().Length == 0)
            {
                AccumulatedLogMessages = string.Empty;
                return;
            }

            await socketTextChannel.SendMessageAsync(messageToSend.ToString());
            AccumulatedLogMessages = string.Empty;
        }
        finally { LoggingSemaphore.Release(); }
    }
}
