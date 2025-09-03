using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataLayer.Components;
public interface IDiscordAuditLogService
{
    public Task<DiscordAuditLog?> FindLastAuditLog(ActionType actionType, SocketGuild guild);
    public Task<MessageDeletedAuditLogProcessedData?> GetMessageDeletedData(DiscordAuditLog auditLog);
}
