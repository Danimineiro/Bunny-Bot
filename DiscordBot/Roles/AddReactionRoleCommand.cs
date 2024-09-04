using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;

namespace DiscordBot.Roles
{
    public class AddRole : ICommandHandler
    {
        public string CommandName { get; } = "add_reaction_role";

        public async Task HandleCommand(SocketSlashCommand command)
        {
            Dictionary<string, object> values = command.Data.Options.ToDictionary(option => option.Name, option => option.Value);

            if (values["reaction_role"] is not SocketRole role) return;
            if (values["reaction_emoji"] is not string emoji) return;
            if (values["message_id"] is not string messageID) return;

            ulong channelID = command.ChannelId!.Value;
            if (command.Data.Options.Count == 4)
            {
                channelID = ((IGuildChannel)values["channel"]).Id;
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
