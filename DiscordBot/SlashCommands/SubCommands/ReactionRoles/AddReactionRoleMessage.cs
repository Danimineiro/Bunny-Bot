using DataLayer.Components;
using DataLayer.Model;
using DataLayer.Model.GlobalData.GlobalEmotes;
using DataLayer.Model.GlobalData.GlobalUsers;
using DataLayer.Model.ServiceModules.ReactionRoles;
using Discord;
using Discord.Net;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.ReactionRoles;

public class AddReactionRoleMessage : ISubCommand
{
    public string CommandName { get; } = "add";

    public string LogNameShort { get; } = "ReactRoleAdd";

    public ServicePresence AssociatedPresence { get; } = ServicePresence.ReactionModule;

    PostCommandAction ICommand.PostCommandAction { get; } = PostCommandAction.SaveServerAndAddPresence;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        if (parms["reaction_role"] is not SocketRole role) throw new CommandHandlerException("The given role could not be parsed.");
        if (parms["reaction_emoji"] is not string reaction) throw new CommandHandlerException("The given reaction could not be parsed.");
        if (parms["message_id"] is not string messageID) throw new CommandHandlerException("The given messageID could not be parsed.");
        if (command.GuildId is not ulong serverID) throw new CommandHandlerException("Couldn't determine a server to provide this action for.");

        SocketGuild guild = DiscordClient.GetGuild(serverID);
        if (guild.GetRole(role.Id) == null) throw new CommandHandlerException($"Please check that the given role is assignable. The role was {role.Name}");

        ulong channelID;
        if (parms.TryGetValue("channel", out object? value) && value is IGuildChannel channel) channelID = channel.Id;
        else if (command.ChannelId is ulong id) channelID = id;
        else throw new CommandHandlerException("Couldn't determine a channelID for the AddReactionRole command.");

        if (Emote.TryParse(reaction, out Emote emote))
        {
            reaction = emote.ToString();
        }

        if (Emoji.TryParse(reaction, out Emoji emoji))
        {
            reaction = emoji.ToString();
        }

        ReactionRoleCreationArgs args = new()
        {
            ChannelID = channelID,
            MessageID = ulong.Parse(messageID),
            Emoji = reaction,
            RoleID = role.Id
        };

        ServerData data = ActiveData.GetGuildData(serverID);
        try
        {
            if (!data.ReactionRoleModule.Add(args, out string reason)) throw new CommandHandlerException(reason);
            if (!data.ReactionRoleModule.ReactionRoleMessages.TryGetValue(args.ReactionRoleMessageID, out ReactionRoleMessage msg)) throw new CommandHandlerException("Couldn't find message in DB right after adding it?");

            await msg.CreateReaction(guild, reaction);
        }
        catch (HttpException ex)
        {
            if (ex.DiscordCode == DiscordErrorCode.UnknownEmoji) throw new CommandHandlerException("**Couldn't fulfill the request:**\nOne or more of the provided emoji couldn't be found. \n-# Please check that the emoji you provided are emoji from your server.");
            return;
        }

        await Logger.Log($"Successfully added a new reactionRoleMessage to the server with ID: {serverID}", source: LogNameShort);
        await command.ModifyOriginalResponseAsync(message => message.Content = $"{ActiveData.RandomEmote(EmoteType.Happy)} Successfully added a new reaction role!");
    }
}
