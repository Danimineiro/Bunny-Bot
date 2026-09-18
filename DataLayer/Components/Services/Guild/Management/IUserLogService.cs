using Discord.WebSocket;

namespace DataLayer.Components.Services.Guild.Management;

public interface IUserLogService
{
    public Task<ScanResults> ScanForumChannelAndCreateGuildUserRestrictionLogEntries(SocketForumChannel forumChannel);
}
