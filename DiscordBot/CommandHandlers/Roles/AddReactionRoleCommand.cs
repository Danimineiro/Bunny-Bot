using DataLayer.Components;
using DataLayer.Model;
using DataLayer.Model.ServiceModules.ReactionRoles;
using Discord;
using Discord.Interactions;
using Discord.Net;
using Discord.Rest;
using Discord.Utils;
using Discord.WebSocket;
using System.Reflection.Metadata.Ecma335;

namespace DiscordBot.CommandHandlers.Roles
{
    public class AddReactionRoleMessage : ICommandHandler
    {
        public string CommandName { get; } = "add_reaction_role";

        public string LogNameShort { get; } = "ReactRole";

        public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
        {
            await command.RespondAsync("Attempting to execute request...");

            if (parms["reaction_role"] is not SocketRole role) throw new CommandHandlerException("The given role could not be parsed.");
            if (parms["reaction_emoji"] is not string emoji) throw new CommandHandlerException("The given emoji could not be parsed.");
            if (parms["message_id"] is not string messageID) throw new CommandHandlerException("The given messageID could not be parsed.");

            ulong channelID;
            if (parms["channel"] is IGuildChannel channel) channelID = channel.Id;
            else if (command.ChannelId is ulong id) channelID = id;
            else throw new CommandHandlerException("Couldn't determine a channelID for the AddReactionRole command.");

            ReactionRoleMessage reactionRoleMessage = new()
            {
                ChannelID = channelID,
                MessageID = ulong.Parse(messageID),
                EmojiRoleDic = new Dictionary<string, ulong>() { { emoji, role.Id } }
            };

            if (command.GuildId is not ulong serverID) throw new CommandHandlerException("Couldn't determing a server to provide this action for.");

            SocketGuild guild = DiscordClient.GetGuild(serverID);
            try
            {
                await reactionRoleMessage.CreateReactions(guild);
            }
            catch (HttpException ex)
            {
                if (ex.DiscordCode == DiscordErrorCode.UnknownEmoji) await command.ModifyOriginalResponseAsync(message => message.Content = "**Couldn't fulfill the request:**\nOne or more of the provided emoji couldn't be found. \n-# Please check that the emoji you provided are emoji from your server.");
                return;
            }

            ServerData data = ActiveServerDatas.GetServer(serverID);
            data.ReactionRoleModule.Add(reactionRoleMessage);
            await Logger.Log("Successfully added a new reactionRoleMessage to the server with ID: {serverID}", source: LogNameShort);

            Emote.TryParse("<:dani_hype:1039260305122938890>", out Emote hype);
            await command.ModifyOriginalResponseAsync(message => message.Content = $"{hype} Successfully added a new reaction role!");

            string formatted = reactionRoleMessage.ToString();
            await Logger.Log(formatted, logSeverity: LogSeverity.Info);
        }
    }
}
