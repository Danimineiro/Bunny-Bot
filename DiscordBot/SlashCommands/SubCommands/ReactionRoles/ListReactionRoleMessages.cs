using DataLayer.Components.Services;
using DataLayer.Components.Services.Commands;
using DataLayer.Components.Services.Guild;
using DataLayer.Model.Guilds.RoleManagement.ReactionRoles;
using DataLayer.Utils;
using Discord;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.ReactionRoles;

internal sealed class ListReactionRoleMessages(DiscordSocketClient DiscordClient, IDiscordClientLogger DiscordClientLogger, IReactionRoleService ReactionRoleService) : IInjectableCommand<ListReactionRoleMessages>
{
    private const string LogNameShort = "ReactRoles";
    public static string CommandName => "reaction_roles list";

    private static string ParseEmoteOrEmoji(GuildReactionRoleMessageEmote emote)
    {
        string emoteString = emote.EmoteString;
        if (Emote.TryParse(emoteString, out Emote resultEmote)) return resultEmote.ToString();
        if (Emoji.TryParse(emoteString, out Emoji resultEmoji)) return resultEmoji.ToString();

        return "Couldn't parse emote.";
    }

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        ulong guildId = command.GetGuildId();
        await DiscordClientLogger.Log($"Attempting to list all reaction role messages for guild with Id: {guildId}.");

        SocketGuild socketGuild = DiscordClient.GetGuild(guildId);

        GuildPermissions guildPermissions = socketGuild.GetUser(DiscordClient.CurrentUser.Id).GuildPermissions;
        ReactionRolesHelper.ErrorIfReactionRolePermissionsUnavailable(guildPermissions);

        int embedIndex = 0;
        GuildReactionRoleMessage[] reactionRoleMessages = ReactionRoleService.GuildReactionRoleMessages(guildId);

        Embed[] embeds = new Embed[reactionRoleMessages.Length];
        foreach (GuildReactionRoleMessage reactionRoleMessage in reactionRoleMessages)
        {
            SocketTextChannel channel = reactionRoleMessage.GetTextChannel(socketGuild);
            IMessage? message = await reactionRoleMessage.GetMessageAsync(socketGuild);

            string emotes = string.Join(" ", reactionRoleMessage.GuildReactionRoleMessageEmotes.Select(emote => $"{ParseEmoteOrEmoji(emote)}: {socketGuild.GetRole(emote.RoleId).Mention}"));
            string messageUrl = message?.GetJumpUrl() ?? $"(ID: {reactionRoleMessage.MessageId})";

            EmbedBuilder embed = new()
            {
                Fields =
                [
                    new() { Name = "Channel:", Value = channel.Mention, IsInline = true },
                    new() { Name = "Message:", Value = messageUrl, IsInline = true },
                    new() { Name = "Emotes:", Value = emotes }
                ]
            };

            embeds[embedIndex++] = embed.Build();
        }

        if (embeds.Length == 0)
        {
            await command.ModifyOriginalResponseAsync(message =>
            {
                message.Content = $"### Reaction role message infos:\nThere are no messages registered as reaction role messages for this server.";
                message.AllowedMentions = new AllowedMentions(AllowedMentionTypes.None);
            });

            return;
        }

        //Discord only allows sending 10 embeds at a time, so we split the embeds onto multiple messages.
        int sendCount = Math.Min(embeds.Length, 10);
        Memory<Embed> embedsNextSend = embeds.AsMemory()[..sendCount];

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Embeds = embedsNextSend.ToArray();
            message.Content = $"### Reaction role message infos:";
            message.AllowedMentions = new AllowedMentions(AllowedMentionTypes.None);
        });

        while (sendCount < embeds.Length)
        {
            int sendingCount = Math.Min(embeds.Length - sendCount, 10);
            embedsNextSend = embeds.AsMemory().Slice(sendCount, sendingCount);
            await command.FollowupAsync(embeds: embedsNextSend.ToArray(), ephemeral: true);

            sendCount += sendingCount;
        }
    }
}
