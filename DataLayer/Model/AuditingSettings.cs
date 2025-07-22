using DataLayer.Components;
using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;

namespace DataLayer.Model;
[PrimaryKey(nameof(Guild) + "Id")]
public class AuditingSettings
{
    [ForeignKey(nameof(Guild) + "Id")] public required DiscordGuild Guild { get; init; }
    public ulong? LoggingChannelID { get; set; }
    public bool ShouldBeLogging { get; set; }

    public bool CanLog(SocketGuild guild, out bool shouldBeLogging, [NotNullWhen(true)] out IMessageChannel? loggingChannel)
    {
        loggingChannel = null;
        shouldBeLogging = ShouldBeLogging;
        if (!ShouldBeLogging) return false;
        if (LoggingChannelID == null) return false;
        SocketGuildChannel channel= guild.GetChannel(LoggingChannelID.Value);
        if (channel is not IMessageChannel logs)
        {
            return false;
        }
        loggingChannel = logs;
        return true;
    }
}
