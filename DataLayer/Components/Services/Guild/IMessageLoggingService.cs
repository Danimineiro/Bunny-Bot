using DataLayer.Model.Guilds.Auditing;
using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataLayer.Components.Services.Guild;
public interface IMessageLoggingService
{
    public Task ChangeAuditingSettings(ulong guildId, Action<AuditingSettings> changeContext);
    public Task MessageDeleted(Cacheable<IMessage, ulong> messageArguments, Cacheable<IMessageChannel, ulong> channelArguments);
    public Task MessageEdited(Cacheable<IMessage, ulong> messageArguments, SocketMessage message, ISocketMessageChannel channel);
    public Task ThreadDeleted(Cacheable<SocketThreadChannel, ulong> deletedThreadCache);
    Task UserBanned(SocketGuild guild, SocketUser user);
    Task UserKicked(SocketGuild guild, SocketUser user);
    public Task UserLeft(SocketGuild guild, SocketUser user);
}
