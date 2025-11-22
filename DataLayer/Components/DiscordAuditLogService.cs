using DataLayer.Model;
using Discord;
using Discord.Rest;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;

namespace DataLayer.Components;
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
            RestAuditLogEntry? entry = (await socketGuild.GetAuditLogsAsync(1, actionType: actionType).FirstAsync()).FirstOrDefault();
            if (entry == null) return null;

            DiscordUser user = await UserService.GetOrCreateUser(entry.User.Id);

            return await CreateOrUpdateDatabaseEntry(entry, socketGuild, user);
        }
        finally
        {
            Semaphore.Release();
        }
    }

    private async Task<DiscordAuditLog?> CreateOrUpdateDatabaseEntry(RestAuditLogEntry entry, SocketGuild socketGuild, DiscordUser user)
    {
        if (DateTimeOffset.UtcNow - entry.CreatedAt > TimeSpan.FromMinutes(2)) return null;

        DiscordGuild guild = await GuildService.GetGuild(socketGuild.Id);
        DiscordAuditLog? auditLog = await DbContext.DiscordAuditLogs
            .FirstOrDefaultAsync(logEntry => logEntry.Guild == guild && logEntry.User == user && logEntry.CreatedAt == entry.CreatedAt);

        if (auditLog == null)
        {
            auditLog = new(entry.Id, entry.CreatedAt, entry.Action) { Guild = guild, User = user };
            DbContext.Add(auditLog);
            await DbContext.SaveChangesAsync();
        }

        switch (entry.Data)
        {
            case MessageDeleteAuditLogData deletedData:
                MessageDeletedAuditLogProcessedData processedData = await CreateOrUpdateMessageDeletedLogEntry(auditLog, deletedData);

                if (processedData.MessageCount == processedData.LoggingProcessedForMessageCount)
                {
                    RestAuditLogEntry? tempEntry = (await socketGuild.GetAuditLogsAsync(1, beforeId:entry.Id, actionType: entry.Action).FirstAsync()).FirstOrDefault();
                    if (tempEntry == null) return null;

                    user = await UserService.GetOrCreateUser(tempEntry.User.Id);

                    return await CreateOrUpdateDatabaseEntry(tempEntry, socketGuild, user);
                }

                break;
        }

        return auditLog;
    }

    public async Task<MessageDeletedAuditLogProcessedData> CreateOrUpdateMessageDeletedLogEntry(DiscordAuditLog auditLog, MessageDeleteAuditLogData data)
    {
        MessageDeletedAuditLogProcessedData? processedData = await DbContext.MessageDeletedAuditLogDatas.FirstOrDefaultAsync(entry => entry.AuditLog == auditLog);
        if (processedData == null)
        {
            DiscordUser target = await UserService.GetOrCreateUser(data.Target.Id);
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
