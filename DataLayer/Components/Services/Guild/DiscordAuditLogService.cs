using DataLayer.Model;
using DataLayer.Model.Guilds;
using DataLayer.Model.Guilds.Auditing;
using DataLayer.Utils;
using Discord;
using Discord.Rest;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;

namespace DataLayer.Components.Services.Guild;

public class DiscordAuditLogService(DiscordDbContext dbContext, IDBDiscordGuildService guildService, IGlobalUserService userService) : IDiscordAuditLogService
{
    private DiscordDbContext DbContext { get; } = dbContext;
    private IDBDiscordGuildService GuildService { get; } = guildService;
    private IGlobalUserService UserService { get; } = userService;
    private SemaphoreSlim Semaphore { get; } = new(1, 1);

    public async Task<DiscordAuditLog?> FindLastAuditLog(ActionType actionType, SocketGuild socketGuild)
    {
        await Semaphore.WaitAsync();

        try
        {
            DiscordGuild guild = await GuildService.GetGuild(socketGuild.Id);

            await foreach (IReadOnlyCollection<RestAuditLogEntry?> entries in socketGuild.GetAuditLogsAsync(20, actionType: actionType))
            {
                foreach (RestAuditLogEntry? entry in entries)
                {
                    if (entry == null) continue;
                    if (DateTimeOffset.UtcNow - entry.CreatedAt > TimeSpan.FromMinutes(5)) continue;

                    DiscordUser user = await DbContext.GetOrCreateUser(entry.User.Id);
                    DiscordAuditLog? auditLog = await DbContext.DiscordAuditLogs.FirstOrDefaultAsync(logEntry => logEntry.Id == entry.Id);

                    if (auditLog == null)
                    {
                        auditLog = new(entry.Id, entry.CreatedAt, entry.Action) { Guild = guild, User = user };
                        DbContext.Add(auditLog);
                        await DbContext.SaveChangesAsync();
                    }

                    if (entry.Data is not MessageDeleteAuditLogData deletedData) continue;

                    MessageDeletedAuditLogProcessedData processedData = await CreateOrUpdateMessageDeletedLogEntry(auditLog, deletedData);

                    // Already processed everything for this entry
                    if (processedData.MessageCount == processedData.LoggingProcessedForMessageCount) continue;

                    return auditLog;
                }
            }

            // Did not find any Audit log regarding deleted Messages within the last 10 log entries that aren't older than 5 minutes
            return null;
        }
        finally
        {
            Semaphore.Release();
        }
    }

    public async Task<MessageDeletedAuditLogProcessedData> CreateOrUpdateMessageDeletedLogEntry(DiscordAuditLog auditLog, MessageDeleteAuditLogData data)
    {
        MessageDeletedAuditLogProcessedData? processedData = await DbContext.MessageDeletedAuditLogDatas.FirstOrDefaultAsync(entry => entry.AuditLog == auditLog);
        if (processedData == null)
        {
            DiscordUser target = await DbContext.GetOrCreateUser(data.Target.Id);
            processedData = new(data.MessageCount, data.ChannelId) { AuditLog = auditLog, Target = target };

            DbContext.Add(processedData);
            await DbContext.SaveChangesAsync();
            return processedData;
        }

        processedData.MessageCount = data.MessageCount;
        await DbContext.SaveChangesAsync();
        return processedData;
    }

    public async Task<MessageDeletedAuditLogProcessedData?> GetMessageDeletedData(DiscordAuditLog auditLog)
    {
        return await DbContext.MessageDeletedAuditLogDatas.FirstOrDefaultAsync(entry => entry.AuditLog == auditLog);
    }
}
