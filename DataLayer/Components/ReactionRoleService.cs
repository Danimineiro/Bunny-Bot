using DataLayer.Model;
using Discord;
using Discord.WebSocket;

namespace DataLayer.Components;
public class ReactionRoleService(DiscordSocketClient socketClient, DiscordDbContext dbContext, IDiscordClientLogger logger, IDBDiscordGuildService guildService) : IReactionRoleService
{
    private DiscordSocketClient SocketClient { get; } = socketClient;
    private DiscordDbContext DbContext { get; } = dbContext;
    private IDBDiscordGuildService GuildService { get; } = guildService;
    private IDiscordClientLogger Logger { get; } = logger;

    private async Task<GuildReactionRoleMessage> GetOrCreateGuildReactionRoleMessage(ulong guildId, ulong channelId, ulong messageId)
    {
        if (await DbContext.GuildReactionRoleMessages.FindAsync(channelId, messageId, guildId) is GuildReactionRoleMessage reactionRoleMessage) return reactionRoleMessage;

        DiscordGuild guild = await GuildService.GetGuild(guildId);
        GuildReactionRoleMessage entity = new(channelId, messageId) { Guild = guild };
        DbContext.Add(entity);
        await DbContext.SaveChangesAsync();

        await Logger.LogInformation($"Successfully added a new {nameof(GuildReactionRoleMessage)} for guild with Id: {guildId}, in channel with id: {channelId} onto message with Id: {messageId}.", "ReactRole");
        return entity;
    }

    private GuildReactionRoleMessage GetReactionRoleMessage(ulong guildId, ulong channelId, ulong messageId)
    {
        if (DbContext.GuildReactionRoleMessages.Find(channelId, messageId, guildId) is not GuildReactionRoleMessage reactionRoleMessage) throw new KeyNotFoundException("A reaction role message with the provided parameters could not be found.");
        return reactionRoleMessage;
    }

    public async Task AddReactionRoleToMessage(ulong guildId, ulong channelId, ulong messageId, ulong roledId, string reactionEmote)
    {
        GuildReactionRoleMessage message = await GetOrCreateGuildReactionRoleMessage(guildId, channelId, messageId);
        GuildReactionRoleMessageEmote emote = new(reactionEmote, roledId) { GuildReactionRoleMessage = message };
        DbContext.Add(emote);

        await DbContext.SaveChangesAsync();

        SocketGuild guild = SocketClient.GetGuild(guildId);
        await emote.CreateReaction(guild, Logger);

        await Logger.LogInformation($"Successfully added a new {nameof(GuildReactionRoleMessageEmote)} with roleId: {roledId} and emoteString: '{reactionEmote}' for guild with Id: {guildId}, in channel with id: {channelId} onto message with Id: {messageId}.", "ReactRole");
    }

    public bool ReactionRolePresentForGuild(ulong guildId, ulong channelId, ulong messageId, string emoteString, out ulong roleId)
    {
        if (DbContext.GuildReactionRoleMessages.Find(channelId, messageId, guildId) is not GuildReactionRoleMessage reactionRoleMessage)
        {
            roleId = ulong.MaxValue;
            return false;
        }

        if (reactionRoleMessage.GuildReactionRoleMessageEmotes.Find(emote => emote.EmoteString == emoteString) is not GuildReactionRoleMessageEmote emote)
        {
            roleId = ulong.MaxValue;
            return false;
        }

        roleId = emote.RoleId;
        return true;
    }

    public async Task RemoveReactionRoleMessage(ulong guildId, ulong channelId, ulong messageId)
    {
        GuildReactionRoleMessage reactionRoleMessage = GetReactionRoleMessage(guildId, channelId, messageId);

        DbContext.Remove(reactionRoleMessage);
        await DbContext.SaveChangesAsync();

        SocketGuild guild = SocketClient.GetGuild(guildId);

        if (guild.CurrentUser.GetPermissions(guild.GetChannel(channelId)).Has(ChannelPermission.ManageMessages))
        {
            await reactionRoleMessage.ClearReactions(guild, Logger);
        }

        await Logger.LogInformation($"Successfully removed a {nameof(GuildReactionRoleMessage)} for guild with Id: {guildId}, in channel with id: {channelId} onto message with Id: {messageId}.", "ReactRole");
    }

    public async Task RemoveReactionRoleMessageEmote(ulong guildId, ulong channelId, ulong messageId, string emoteString)
    {
        GuildReactionRoleMessage reactionRoleMessage = GetReactionRoleMessage(guildId, channelId, messageId);
        if (reactionRoleMessage.GuildReactionRoleMessageEmotes.Find(emote => emote.EmoteString == emoteString) is not GuildReactionRoleMessageEmote emote)
        {
            throw new KeyNotFoundException($"A reaction role message emote with the provided emote of '{emoteString}' could not be found.");
        }

        DbContext.Remove(emote);
        await DbContext.SaveChangesAsync();

        SocketGuild guild = SocketClient.GetGuild(guildId); 
        
        if (guild.CurrentUser.GetPermissions(guild.GetChannel(channelId)).Has(ChannelPermission.ManageMessages))
        {
            await emote.RemoveReaction(guild, Logger);
            await Logger.LogInformation($"Successfully removed a {nameof(GuildReactionRoleMessageEmote)} for guild with Id: {guildId}, in channel with id: {channelId} onto message with Id: {messageId}.", "ReactRole");
        }
    }

    public async Task RemoveReactionRoleMessageEmote(ulong guildId, ulong channelId, ulong messageId, ulong roleId)
    {
        GuildReactionRoleMessage reactionRoleMessage = GetReactionRoleMessage(guildId, channelId, messageId);
        if (reactionRoleMessage.GuildReactionRoleMessageEmotes.Find(emote => emote.RoleId == roleId) is not GuildReactionRoleMessageEmote emote)
        {
            throw new KeyNotFoundException($"A reaction role message emote with the provided role of '{roleId}' could not be found.");
        }

        DbContext.Remove(emote);
        await DbContext.SaveChangesAsync();

        SocketGuild guild = SocketClient.GetGuild(guildId);

        if (guild.CurrentUser.GetPermissions(guild.GetChannel(channelId)).Has(ChannelPermission.ManageMessages))
        {
            await emote.RemoveReaction(guild, Logger);
            await Logger.LogInformation($"Successfully removed a {nameof(GuildReactionRoleMessageEmote)} for guild with Id: {guildId}, in channel with id: {channelId} onto message with Id: {messageId}.", "ReactRole");
        }
    }

    public GuildReactionRoleMessage[] GuildReactionRoleMessages(ulong guildId) 
        => [.. DbContext.GuildReactionRoleMessages.Where(message => message.Guild.Id == guildId)];
}
