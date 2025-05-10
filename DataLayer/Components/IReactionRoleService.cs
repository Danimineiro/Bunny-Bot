using DataLayer.Model;

namespace DataLayer.Components;
public interface IReactionRoleService
{
    public bool ReactionRolePresentForGuild(ulong guildId, ulong channelId, ulong messageId, string emoteString, out ulong roleId);

    public Task AddReactionRoleToMessage(ulong guildId, ulong channelId, ulong messageId, ulong roldId, string reactionEmote);

    public Task RemoveReactionRoleMessage(ulong guildId, ulong channelId, ulong messageId);

    public GuildReactionRoleMessage[] GuildReactionRoleMessages(ulong guildId);
    Task RemoveReactionRoleMessageEmote(ulong guildId, ulong channelId, ulong messageId, ulong roleId);
    Task RemoveReactionRoleMessageEmote(ulong guildId, ulong channelId, ulong messageId, string emoteString);
}
