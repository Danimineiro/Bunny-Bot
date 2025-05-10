using DataLayer.Components;
using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;

namespace DataLayer.Model;

[PrimaryKey(nameof(ChannelId), nameof(MessageId), "GuildId")]
public record GuildReactionRoleMessage(ulong ChannelId, ulong MessageId)
{
    public ulong ChannelId { get; private init; } = ChannelId;
    public ulong MessageId { get; private init; } = MessageId;

    public required DiscordGuild Guild { get; init; }
    public List<GuildReactionRoleMessageEmote> GuildReactionRoleMessageEmotes { get; } = [];

    public void AddReactionEmote(string emoteString, ulong roleId)
    {
        GuildReactionRoleMessageEmotes.Add(new(emoteString, roleId) { GuildReactionRoleMessage = this });
    }

    public SocketTextChannel GetTextChannel(SocketGuild guild) => guild.GetTextChannel(ChannelId);

    public async Task<IMessage> GetMessageAsync(SocketGuild guild)
    {
        SocketGuildChannel channel = guild.GetChannel(ChannelId);
        IMessage message = channel.GetChannelType() switch
        {
            ChannelType.Text => await ((SocketTextChannel)channel).GetMessageAsync(MessageId),
            ChannelType.PublicThread => await ((SocketThreadChannel)channel).GetMessageAsync(MessageId),
            var type => throw new InvalidOperationException($"Couldn't interpret the channel type from channel with Id: {ChannelId}. Channel type is {type}")
        };

        return message;
    }

    //public async Task CreateReactions(SocketGuild guild, IDiscordClientLogger logger)
    //{
    //    List<string> unparseableEmotes = [];
    //    List<Exception> exceptions = [];
    //    foreach (string emoji in GuildReactionRoleMessageEmotes.Select(emote => emote.EmoteString))
    //    {
    //        try
    //        {
    //            if (!await CreateReaction(guild, emoji, logger)) unparseableEmotes.Add(emoji);
    //        }
    //        catch (Exception ex)
    //        {
    //            unparseableEmotes.Add(emoji);
    //            exceptions.Add(ex);
    //        }
    //    }

    //    if (unparseableEmotes.Count == 0) return;
    //    await logger.Log($"Couldn't parse emoji: {string.Join(", ", unparseableEmotes)} for Guild: {guild.Name}. Removing them from DB...", LogSeverity.Warning, source: "Reactions");

    //    foreach (string entry in unparseableEmotes) EmojiRoleDic.Remove(entry, out _);

    //    if (exceptions.Count == 0) return;
    //    SocketTextChannel textChannel = guild.GetTextChannel(ChannelId);
    //    throw new AggregateException($"An error occured while attempting to add Emoji to a reaction message with Guild: {guild.Id}, in Channel: {textChannel.Name} at MessageId {MessageId}", exceptions);
    //}

    public async Task<bool> CreateReaction(SocketGuild guild, string emoji, IDiscordClientLogger logger)
    {
        IMessage message = await GetMessageAsync(guild);

        if (!Emote.TryParse(emoji, out Emote emote)) return false;

        if (message.Reactions.ContainsKey(emote)) return true;

        await message.AddReactionAsync(emote);
        await logger.Log($"Added {emote} reaction onto Message with an Id of {MessageId} in Channel with Id {ChannelId}", source: "Reactions");
        return true;
    }

    public async Task<bool> RemoveReaction(SocketGuild guild, string emoji, IDiscordClientLogger logger)
    {
        IMessage message = await GetMessageAsync(guild);

        if (!Emote.TryParse(emoji, out Emote emote)) return false;

        await message.RemoveAllReactionsForEmoteAsync(emote);
        await logger.Log($"Removed {emote} reaction from Message with an Id of {MessageId} in Channel with Id {ChannelId}", source: "Reactions");
        return true;
    }

    public async Task ClearReactions(SocketGuild guild, IDiscordClientLogger logger)
    {
        IMessage message = await GetMessageAsync(guild);

        foreach (string emoji in GuildReactionRoleMessageEmotes.Select(emote => emote.EmoteString))
        {
            if (!Emote.TryParse(emoji, out Emote emote)) continue;
            await message.RemoveAllReactionsForEmoteAsync(emote);
            await logger.Log($"Removed {emote} reaction from Message with an Id of {MessageId} in Channel with Id {ChannelId}", source: "Reactions");
        }
    }
}
