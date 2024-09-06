using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;

namespace DiscordBot.CommandHandlers.Roles
{
    public class AddRole : ICommandHandler
    {
        public string CommandName { get; } = "add_reaction_role";

        public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
        {
            if (parms["reaction_role"] is not SocketRole role) return;
            if (parms["reaction_emoji"] is not string emoji) return;
            if (parms["message_id"] is not string messageID) return;

            ulong channelID;
            if (parms["channel"] is IGuildChannel channel)
            {
                channelID = channel.Id;
            }
            else if (command.ChannelId is ulong id)
            {
                channelID = id;
            }
            else
            {
                throw new NullReferenceException("Couldn't determine a channelID for the AddReactionRole command");
            }

            ReactionRoleMessage reactionRoleMessage = new()
            {
                ChannelID = channelID,
                MessageID = ulong.Parse(messageID),
                EmojiRoleDic = new Dictionary<string, ulong>() { { emoji, role.Id } }
            };

            string formatted = reactionRoleMessage.ToString();
            await command.RespondAsync($"I don't know how to write to json yet, so here's some text instead :3 {formatted}");
            await Logger.Log(formatted, logSeverity: LogSeverity.Info);
        }
    }
}
