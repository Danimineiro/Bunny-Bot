using DataLayer.Components;
using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;

namespace DataLayer.Model;
[PrimaryKey(nameof(Guild) + "Id")]
public class AuditingSettings
{
    [ForeignKey(nameof(Guild) + "Id")] public required DiscordGuild Guild { get; init; }
    public ulong? LoggingChannelID { get; set; }
    public bool ShouldBeLogging { get; set; }

    public delegate Task OnResolveLogging(bool shouldBeLogging, SocketGuild guild, IChannel? channel);
    public delegate Task OnCanLog(IMessageChannel messageChannel);
    public async Task CanLog(SocketGuild guild, OnResolveLogging? onResolveLogging, OnCanLog? onCanLog = null)
    {
        if (!ShouldBeLogging || LoggingChannelID == null)
        {
            if(onResolveLogging!=null)
                await onResolveLogging(ShouldBeLogging, guild, null);
            return;
        }
        SocketGuildChannel channel = guild.GetChannel(LoggingChannelID.Value);
        if (channel is not ISocketMessageChannel logs)
        {
            if(onResolveLogging!=null)
                await onResolveLogging(ShouldBeLogging, guild, channel);
            return;
        }
        if(onResolveLogging!=null)
            await onResolveLogging(ShouldBeLogging, guild, logs);
        if(onCanLog!=null)
            await onCanLog(logs);
    }
}
