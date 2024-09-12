using Discord;
using Discord.WebSocket;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBot.SlashCommands.SubCommands.BirthdayCommands
{
    internal class AddBDay : ISubCommandHandler
    {
        public string SubCommandName => "set";

        public string LogNameShort => "bday_set";

        public Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
        {
            SelectMenuBuilder builder = new SelectMenuBuilder()
                .WithPlaceholder("Month")
                .WithCustomId("Month-select")
                .WithMinValues(1)
                .WithMaxValues(1)
                .AddOption("Test","test value","test description")
                .AddOption("Test 2 ", "test value", "test description");
            
            ComponentBuilder compB = new ComponentBuilder().WithSelectMenu(builder);

            return command.RespondAsync(components: compB.Build());
            
        }
    }
}
