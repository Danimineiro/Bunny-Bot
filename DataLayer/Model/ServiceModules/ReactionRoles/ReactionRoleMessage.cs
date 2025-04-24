using DataLayer.Components;
using Discord;
using Discord.WebSocket;
using System.Collections.Concurrent;
using System.Numerics;
using System.Text.Json.Serialization;

namespace DataLayer.Model.ServiceModules.ReactionRoles;

public readonly record struct ReactionRoleMessage()
{
    public required ulong ChannelID { get; init; }

    public required ulong MessageID { get; init; }

    public ConcurrentDictionary<string, ulong> EmojiRoleDic { get; init; } = [];

    public DateTime LastValidation { get; init; } = DateTime.UtcNow;

    [JsonIgnore]
    public readonly BigInteger ReactionRoleMessageID => ReactionRoleModule.GetBigInt(ChannelID, MessageID);

    public readonly SocketTextChannel GetTextChannel(SocketGuild guild) => guild.GetTextChannel(ChannelID);

    public readonly async Task<IMessage> GetMessageAsync(SocketGuild guild)
    {
        SocketGuildChannel channel = guild.GetChannel(ChannelID);
        IMessage message = channel.GetChannelType() switch
        {
            ChannelType.Text => await ((SocketTextChannel)channel).GetMessageAsync(MessageID),
            ChannelType.PublicThread => await ((SocketThreadChannel)channel).GetMessageAsync(MessageID),
            var type => throw new InvalidOperationException($"Couldn't interpret the channel type from channel with ID: {ChannelID}. Channel type is {type}")
        };

        return message;
    }

    public readonly async Task CreateReactions(SocketGuild guild, IDiscordClientLogger logger)
    {
        List<string> unparseableEmotes = [];
        List<Exception> exceptions = [];
        foreach (string emoji in EmojiRoleDic.Keys)
        {
            try
            {
                if (!await CreateReaction(guild, emoji, logger)) unparseableEmotes.Add(emoji);
            }
            catch (Exception ex)
            {
                unparseableEmotes.Add(emoji);
                exceptions.Add(ex);
            }
        }

        if (unparseableEmotes.Count == 0) return;
        await logger.Log($"Couldn't parse emoji: {string.Join(", ", unparseableEmotes)} for Guild: {guild.Name}. Removing them from DB...", LogSeverity.Warning, source: "Reactions");

        foreach (string entry in unparseableEmotes) EmojiRoleDic.Remove(entry, out _);

        if (exceptions.Count == 0) return;
        SocketTextChannel textChannel = guild.GetTextChannel(ChannelID);
        throw new AggregateException($"An error occured while attempting to add Emoji to a reaction message with Guild: {guild.Id}, in Channel: {textChannel.Name} at MessageID {MessageID}", exceptions);
    }

    public readonly async Task<bool> CreateReaction(SocketGuild guild, string emoji, IDiscordClientLogger logger)
    {
        IMessage message = await GetMessageAsync(guild);

        if (!Emote.TryParse(emoji, out Emote emote)) return false;

        if (message.Reactions.ContainsKey(emote)) return true;

        await message.AddReactionAsync(emote);
        await logger.Log($"Added {emote} reaction onto Message with an id of {MessageID} in Channel with ID {ChannelID}", source: "Reactions");
        return true;
    }

    public readonly async Task<bool> RemoveReaction(SocketGuild guild, string emoji, IDiscordClientLogger logger)
    {
        IMessage message = await GetMessageAsync(guild);

        if (!Emote.TryParse(emoji, out Emote emote)) return false;

        await message.RemoveAllReactionsForEmoteAsync(emote);
        await logger.Log($"Removed {emote} reaction from Message with an id of {MessageID} in Channel with ID {ChannelID}", source: "Reactions");
        return true;
    }

    public readonly async Task ClearReactions(SocketGuild guild, IDiscordClientLogger logger)
    {
        IMessage message = await GetMessageAsync(guild);

        foreach (string emoji in EmojiRoleDic.Keys)
        {
            if (!Emote.TryParse(emoji, out Emote emote)) continue;
            await message.RemoveAllReactionsForEmoteAsync(emote);
            await logger.Log($"Removed {emote} reaction from Message with an id of {MessageID} in Channel with ID {ChannelID}", source: "Reactions");
        }
    }
}
