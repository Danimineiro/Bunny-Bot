using Discord;
using Discord.WebSocket;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBot.CommandHandlers
{
    internal class AddEmote : ICommandHandler
    {
        public string CommandName => "add_emote";

        public string LogNameShort => "EmoteAdd";

        public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
        {
            await command.RespondAsync("Attempting to add the emote...");

            if (parms["reaction_type"] is not IReadOnlyCollection<SocketSlashCommandDataOption> Options) throw new CommandHandlerException("The options couldn't be parsed ;w;");

            Dictionary<string, object> parmsInner = Options.ToDictionary(option => option.Name, option => option.Value);

            if (parms["reaction_emoji"] is not string emoji) throw new CommandHandlerException("The emoji couldn't be parsed ;w;");
            if (!Emote.TryParse(emoji, out Emote emote)) throw new CommandHandlerException("The emoji couldn't be parsed ;w;");

            await command.ModifyOriginalResponseAsync(message => message.Content = $"Found your emote: {emote}... Adding it!");


            await command.ModifyOriginalResponseAsync(message => message.Content = "Successfully added the emote!");
        }

    }
}
