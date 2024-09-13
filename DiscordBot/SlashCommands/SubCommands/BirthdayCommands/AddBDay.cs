using Discord;
using Discord.WebSocket;
using System.Globalization;

namespace DiscordBot.SlashCommands.SubCommands.BirthdayCommands
{
    internal class AddBDay : ISubCommandHandler
    {
        public string SubCommandName => "add";

        public string LogNameShort => "bday_set";
        private SelectMenuBuilder? builder = null;
        private SelectMenuBuilder SelectMenuBuilder
        {
            get
            {
                if (builder!=null)
                {
                    return builder;
                }
                DiscordClient.Client.SocketClient.SelectMenuExecuted += SelectMenuMonth;
                builder = new SelectMenuBuilder()
                .WithPlaceholder("Month")
                .WithCustomId("Month-select")
                .WithMinValues(1)
                .WithMaxValues(1);
                for (int i = 1; i <= 12; i++)
                {
                    string monthName = CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(i);

                    builder.AddOption(monthName, i.ToString());
                }
                
                return builder;
            }
        }
        private SelectMenuBuilder SelectDayMenuBuilder(int month)
        {
                DiscordClient.Client.SocketClient.SelectMenuExecuted += SelectDay;
                SelectMenuBuilder dayBuilder = new SelectMenuBuilder()
                .WithPlaceholder("Day")
                .WithCustomId("Day-select")
                .WithMinValues(1)
                .WithMaxValues(1);
                for (int i = 1; i <= DateTime.DaysInMonth(2001,month); i++)
                {
                   dayBuilder.AddOption(i.ToString(), i.ToString());
                }

                return dayBuilder;
            
        }

        private async Task SelectDay(SocketMessageComponent component)
        {
            await Task.CompletedTask;
        }

        private async Task SelectMenuMonth(SocketMessageComponent component)
        {
            if (component.Data.CustomId != "Month-select") return;
            int data = int.Parse(string.Join(",",component.Data.Values));
            await component.RespondAsync(components:new ComponentBuilder().WithSelectMenu(SelectDayMenuBuilder(data)).Build());
        }

        public Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
        {
            
            
            ComponentBuilder compB = new ComponentBuilder().WithSelectMenu(SelectMenuBuilder);
            
            return command.RespondAsync(components: compB.Build(),ephemeral:true);

        }
    }
}
