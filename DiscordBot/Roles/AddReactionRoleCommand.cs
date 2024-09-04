using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using DiscordBot.Model;

namespace DiscordBot.Roles
{
    public class AddRole : ICommandHandler
    {
        public string CommandName { get; } = "AddReactionRole";

        public async Task HandleCommand(SocketSlashCommand command)
        {
            IReadOnlyCollection<SocketSlashCommandDataOption> options = command.Data.Options;

            if (options.ElementAt(0).Value is not SocketRole role || role == null) return;
            if (options.ElementAt(1).Value is not string emoji || emoji == null) return;
            if (options.ElementAt(2).Value is not string messageID || messageID == null) return;

            ulong channelID = command.ChannelId!.Value;
            if (command.Data.Options.Count == 4)
            {
                channelID = ((IGuildChannel)command.Data.Options.ElementAt(3).Value).Id;
            }

            ReactionRoleMessage reactionRoleMessage = new()
            {
                ChannelID = channelID,
                MessageID = ulong.Parse(messageID),
                EmojiRoleDic = new Dictionary<string, string>() { { emoji, role.Name } }
            };
            string formatted = reactionRoleMessage.ToString();
            await command.RespondAsync($"I don't know how to write to json yet, so here's some text instead :3 {formatted}");
            await Logger.Log(formatted, logSeverity: LogSeverity.Info);
        }
    }
}
