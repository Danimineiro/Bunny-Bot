using DataLayer.Model.Guilds.Auditing;
using Discord;
using Discord.WebSocket;

namespace DataLayer.Components.Services.Guild;

public interface IDiscordAuditLogService
{
    public Task<DiscordAuditLog?> FindLastAuditLog(ActionType actionType, SocketGuild guild);
    public Task<MessageDeletedAuditLogProcessedData?> GetMessageDeletedData(DiscordAuditLog auditLog);
}
