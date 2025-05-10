using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.ReactionRoles;

internal sealed class ListReactionRoleMessages : ISubCommand
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IReactionRoleService ReactionRoleService { get; } = Program.Services.GetRequiredService<IReactionRoleService>();
    private DiscordSocketClient DiscordClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();

    public string CommandName { get; } = "list";
    public string LogNameShort { get; } = "ReactionsList";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.DoNothing;
    public ServicePresence AssociatedPresence { get; } = ServicePresence.None;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        if (command.GuildId is not ulong guildId) throw new CommandHandlerException("Couldn't determine your Server ID");

        SocketGuild socketGuild = DiscordClient.GetGuild(guildId);

        int embedIndex = 0;
        GuildReactionRoleMessage[] reactionRoleMessages = ReactionRoleService.GuildReactionRoleMessages(guildId);

        Embed[] embeds = new Embed[reactionRoleMessages.Length];
        foreach (GuildReactionRoleMessage reactionRoleMessage in reactionRoleMessages)
        {
            SocketTextChannel channel = reactionRoleMessage.GetTextChannel(socketGuild);
            IMessage message = await reactionRoleMessage.GetMessageAsync(socketGuild);

            string emotes = string.Join(" ", reactionRoleMessage.GuildReactionRoleMessageEmotes.Select(emote => $"{Emote.Parse(emote.EmoteString)}: {socketGuild.GetRole(emote.RoleId).Mention}"));

            EmbedBuilder embed = new()
            {
                Fields =
                [
                    new() { Name = "Channel:", Value = channel.Mention, IsInline = true },
                    new() { Name = "Message:", Value = message.GetJumpUrl(), IsInline = true },
                    new() { Name = "Emotes:", Value = emotes }
                ]
            };

            embeds[embedIndex++] = embed.Build();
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

        await DiscordClientLogger.Log($"Listing all reaction role messages for guild with ID: {command.GuildId}");
    }
}
