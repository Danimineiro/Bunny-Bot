using DataLayer.Components;
using Discord;
using Discord.Net;
using Discord.WebSocket;

namespace DataLayer.Model.ServiceModules.ReactionRoles;

public readonly record struct ReactionRoleMessage()
{
    public required ulong ChannelID { get; init; }

    public required ulong MessageID { get; init; }

    public Dictionary<string, ulong> EmojiRoleDic { get; init; } = [];

    public DateTime LastValidation { get; init; } = DateTime.UtcNow;

    private static RequestOptions CreatingMessageOptions { get; } = new()
    {
        AuditLogReason = "Adding reaction role emotes on a message",
        RetryMode = RetryMode.RetryTimeouts
    };

    public async Task CreateReactions(SocketGuild guild)
    {
        SocketTextChannel textChannel = guild.GetTextChannel(ChannelID);
        IMessage message = await textChannel.GetMessageAsync(MessageID, CreatingMessageOptions);

        List<string> unparseableEmotes = [];
        foreach (string emoji in EmojiRoleDic.Keys)
        {
            if (!Emote.TryParse(emoji, out Emote emote)) unparseableEmotes.Add(emoji);

            if (message.Reactions.ContainsKey(emote)) continue;

            await message.AddReactionAsync(emote);
        }

        await Logger.Log($"Couldn't parse emoji: {string.Join(", ", unparseableEmotes)}", LogSeverity.Warning, source: "Reactions");
    }
}
