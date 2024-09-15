using DataLayer.Components;
using DataLayer.Model.GlobalData;
using DataLayer.Model.GlobalData.GlobalUsers;
using Discord;
using Discord.WebSocket;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Globalization;

namespace DiscordBot.SlashCommands.SubCommands.Birthdays
{
    internal class AddBDay : ISubCommandHandler
    {
        private static readonly ConcurrentDictionary<ulong, SocketSlashCommand> commandPairs = [];
        public string SubCommandName { get; } = "add";
        public string LogNameShort { get; } = "bday_set";
        public PostCommandAction PostCommandAction { get; } = PostCommandAction.DoNothing;
        public ServicePresence AssociatedPresence { get; } = ServicePresence.None;

        private SelectMenuBuilder? builder = null;
        private SelectMenuBuilder SelectMenuBuilder => builder ??= CreateBuilder();

        private SelectMenuBuilder CreateBuilder()
        {
            DiscordClient.Client.SocketClient.SelectMenuExecuted += SelectMenuMonth;

            builder = new SelectMenuBuilder() 
            { 
                Placeholder = "Month",
                CustomId = "Month-select",
                MinValues = 1,
                MaxValues = 1
            };

            for (int i = 1; i <= 12; i++)
            {
                string monthName = CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(i);

                builder.AddOption(monthName, i.ToString());
            }

            return builder;
        }
        
        private SelectMenuBuilder SelectDayMenuBuilder(int month)
        {
            DiscordClient.Client.SocketClient.SelectMenuExecuted += SelectDay;
            SelectMenuBuilder dayBuilder = new SelectMenuBuilder()
            .WithPlaceholder("Day")
            .WithCustomId("Day-select1")
            .WithMinValues(1)
            .WithMaxValues(1);
            for (int i = 1; i <=24; i++)
            {
                dayBuilder.AddOption(i.ToString(), $"{i}_{month}");
            }
            dayBuilder.AddOption("More days", $"More_{month}");
            return dayBuilder;

        }

        private async Task SelectDay(SocketMessageComponent component)
        {
            if (component.Data.CustomId != "Day-select1") return;
            await component.DeferAsync(true);
            DiscordClient.Client.SocketClient.SelectMenuExecuted -= SelectDay;
            string data = string.Join(",", component.Data.Values);
            string[] split = data.Split('_');
            int month = int.Parse(split[1]);
            if (split[0]=="More")
            {
                //Add more days action to listener
                DiscordClient.Client.SocketClient.SelectMenuExecuted += SelectMoreDay;
                
                //Build new days menu
                SelectMenuBuilder dayBuilder = new SelectMenuBuilder()
                .WithPlaceholder("Day")
                .WithCustomId("Day-select2")
                .WithMinValues(1)
                .WithMaxValues(1);
                for (int i = 24; i <= DateTime.DaysInMonth(2001, month); i++)
                {
                    dayBuilder.AddOption(i.ToString(), $"{i}_{month}");
                }

                SocketSlashCommand command = commandPairs[component.User.Id];
                await command.ModifyOriginalResponseAsync(message =>
                {

                    message.Components = new ComponentBuilder().WithSelectMenu(dayBuilder).Build();
                });
                //await component.RespondAsync(ephemeral:false, components: new ComponentBuilder().WithSelectMenu(dayBuilder).Build());
                return;
            }
            int day = int.Parse(split[0]);
            bool result = await AddBirthday(day, month,component.User.Id);
            if (!result)
            {
                throw new CommandHandlerException($"Response for {component.User.Id} was too old!");
            }
           
        }

        private async Task<bool> AddBirthday(int day, int month, ulong user)
        {
            //We have month/day
            //Do something with it here
            if (!commandPairs.Remove(user, out SocketSlashCommand? command))
            {
                throw new CommandHandlerException($"Command for {user} not found");
            }
            bool stillHasTime = CheckIfTimeForResponsePassed(command);
            if (!stillHasTime)
            {
                return false;
            }
            if (command.GuildId == null)
            {
                throw new CommandHandlerException($"Somehow a guild was null!!!");
            }
            await command.ModifyOriginalResponseAsync(message =>
            {

                    message.Content = $"Your birthday is {month}/{day}!";
                    message.Components = null;
            });
            ulong guild = command.GuildId.Value;
            await ActiveData.AddOrCreateBirthdayEntryInGuild(month,day,guild,user);
            await ActiveData.AddServicePresenceToUserAsync(user, guild,ServicePresence.BirthdayModule);
            await Logger.Log("Someone added their b-day!", source: LogNameShort);
            return true;
        }

        private static bool CheckIfTimeForResponsePassed(SocketSlashCommand command)
        {
            return command.CreatedAt.AddMinutes(15) >= DateTimeOffset.Now;
        }

        private async Task SelectMoreDay(SocketMessageComponent component)
        {
            if (component.Data.CustomId != "Day-select2") return;
            await component.DeferAsync(true);
            DiscordClient.Client.SocketClient.SelectMenuExecuted -= SelectMoreDay;
            string data = string.Join(",", component.Data.Values);
            string[] split = data.Split('_');
            int day = int.Parse(split[0]);
            int month = int.Parse(split[1]);
            bool result = await AddBirthday(day, month, component.User.Id);
            if (!result)
            {
                throw new CommandHandlerException($"Response for {component.User.Id} was too old!");
            }
        }

        private async Task SelectMenuMonth(SocketMessageComponent component)
        {
            if (component.Data.CustomId != "Month-select") return;
            //Tells discord we are responding
            await component.DeferAsync(true);

            int data = int.Parse(string.Join(",", component.Data.Values));
            SocketSlashCommand command = commandPairs[component.User.Id];
            await command.ModifyOriginalResponseAsync(message =>
            {

                message.Components = new ComponentBuilder().WithSelectMenu(SelectDayMenuBuilder(data)).Build();
            });
        }

        public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
        {

            ulong user = command.User.Id;
            ComponentBuilder compB = new ComponentBuilder().WithSelectMenu(SelectMenuBuilder);
            commandPairs[user]= command;
            await command.RespondAsync(components: compB.Build(), ephemeral: true);

        }
    }
}
