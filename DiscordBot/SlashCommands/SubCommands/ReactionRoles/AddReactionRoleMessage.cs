using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.Net;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.ReactionRoles;

public class AddReactionRoleMessage : ISubCommand
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IReactionEmoteService ReactionEmoteService { get; } = Program.Services.GetRequiredService<IReactionEmoteService>();
    private IReactionRoleService ReactionRoleService { get; } = Program.Services.GetRequiredService<IReactionRoleService>();

    private DiscordSocketClient DiscordClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();

    public string CommandName { get; } = "add";
    public string LogNameShort { get; } = "ReactRoleAdd";

    public ServicePresence AssociatedPresence { get; } = ServicePresence.ReactionModule;

    PostCommandAction ICommand.PostCommandAction { get; } = PostCommandAction.SaveServerAndAddPresence;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();
        SocketGuild guild = DiscordClient.GetGuild(guildId);

        if (parms["reaction_role"] is not SocketRole role) throw new CommandHandlerException("The given role could not be parsed.");
        if (parms["reaction_emoji"] is not string emoteString) throw new CommandHandlerException("The given reaction could not be parsed.");
        if (parms["message_link"] is not string message_link) throw new CommandHandlerException("The given message link could not be parsed.");

        guild.VerifyMessageLink(message_link, out ulong channelId, out ulong messageId);
        VerifyAndParseReaction(ref emoteString);

        if (guild.GetRole(role.Id) == null) throw new CommandHandlerException($"Please check that the given role is assignable. The role was {role.Name}");

        try
        {
            await ReactionRoleService.AddReactionRoleToMessage(guildId, channelId, messageId, role.Id, emoteString);
        }
        catch (HttpException ex)
        {
            if (ex.DiscordCode == DiscordErrorCode.UnknownEmoji) throw new CommandHandlerException("**Couldn't fulfill the request:**\nOne or more of the provided emoji couldn't be found. \n-# Please check that the emoji you provided are emoji from your server.");
            return;
        }

        await DiscordClientLogger.Log($"Successfully added a new reactionRoleMessage to the server with ID: {guildId}", source: LogNameShort);
        await command.ModifyOriginalResponseAsync(message => message.Content = $"{ReactionEmoteService.RandomEmote(guildId, EmoteType.Happy)} Successfully added a new reaction role to your [message]({message_link})!");
    }

    private static void VerifyAndParseReaction(ref string reaction)
    {
        if (Emote.TryParse(reaction, out Emote emote))
        {
            reaction = emote.ToString();
            return;
        }

        if (Emoji.TryParse(reaction, out Emoji emoji))
        {
            reaction = emoji.ToString();
            return;
        }

        throw new CommandHandlerException($"The given reaction \"{reaction}\" couldn't be parsed as either Emoji or Emote.");
    }    
}
