using DataLayer.Components;
using DataLayer.Model;
using DataLayer.Model.GlobalData.GlobalUsers;
using DataLayer.Model.ServiceModules.Birthdays;
using DataLayer.Model.ServiceModules.Emotes;
using Discord;
using Discord.WebSocket;
using System.Collections.Concurrent;
using System.Globalization;

namespace DiscordBot.SlashCommands.SubCommands.Birthdays
{
    internal class AddBirthday : ISubCommand
    {
        private static readonly ConcurrentDictionary<ulong, SocketSlashCommand> commandPairs = [];
        public string CommandName { get; } = "add";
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
            for (int i = 1; i <= 24; i++)
            {
                dayBuilder.AddOption(i.ToString(), $"{i}_{month}");
            }
            dayBuilder.AddOption("More days", $"More_{month}");
            return dayBuilder;

        }

        private async Task<bool> AddBirthdayDate(int day, int month, ulong userID)
        {
            if (!commandPairs.Remove(userID, out SocketSlashCommand? command)) throw new CommandHandlerException($"Command for {userID} not found");
            
            if (!CheckIfTimeForResponsePassed(command)) return false;

            ulong guildID = command.GetGuildID(); //Fail early if it can't be found here
            
            string dayString = day switch
            {
                1 => "1st",
                2 => "2nd",
                3 => "3rd",
                int n => $"{n}th"
            };

            string newMessage = $"{command.User.Mention}, your birthday has been set to the *{dayString} of {CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(month)}!*";

            await command.DeleteOriginalResponseAsync();

            SocketGuild socketGuild = DiscordClient.GetSocketGuild(guildID);
            SocketGuildUser socketUser = socketGuild.GetUser(userID);
            ServerData data = ActiveData.GetGuildData(guildID);
            BirthdayModule birthdayModule = data.BirthdayModule;

            EmbedBuilder embed = new()
            {
                Author = new()
                {
                    Name = socketUser.DisplayName,
                    IconUrl = socketUser.GetDisplayAvatarUrl()
                },
                Color = birthdayModule.RandomColor,
                Title = "Birthday information",
                Description = newMessage,
                Footer = new() { IconUrl = data.RandomEmote(EmoteType.Heart).Url, Text = $"Are you excited for it?" }
            };

            await command.Channel.SendMessageAsync(embed: embed.Build());

            ActiveData.AddOrCreateBirthdayEntryInGuild(month, day, guildID, userID);
            await ActiveData.AddServicePresenceToUserAsync(userID, guildID, ServicePresence.BirthdayModule);
            await Logger.Log("Someone added their b-day!", source: LogNameShort);
            return true;
        }

        private static bool CheckIfTimeForResponsePassed(SocketSlashCommand command) => command.CreatedAt.AddMinutes(15) >= DateTimeOffset.Now;

        private async Task SelectMoreDay(SocketMessageComponent component)
        {
            if (component.Data.CustomId != "Day-select2") return;
            await component.DeferAsync(true);
            DiscordClient.Client.SocketClient.SelectMenuExecuted -= SelectMoreDay;
            string data = string.Join(",", component.Data.Values);
            string[] split = data.Split('_');
            int day = int.Parse(split[0]);
            int month = int.Parse(split[1]);
            bool result = await AddBirthdayDate(day, month, component.User.Id);
            if (!result)
            {
                throw new CommandHandlerException($"Response for {component.User.Id} was too old!");
            }
        }

        public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
        {

            ulong user = command.User.Id;
            ComponentBuilder compB = new ComponentBuilder().WithSelectMenu(SelectMenuBuilder);
            commandPairs[user] = command;
            await command.RespondAsync("Please select the month your birthday is in:", components: compB.Build(), ephemeral: true);
        }

        private async Task SelectMenuMonth(SocketMessageComponent component)
        {
            if (component.Data.CustomId != "Month-select") return;

            //Tells discord we are responding
            await component.DeferAsync(true);

            int data = int.Parse(string.Join(",", component.Data.Values));
            SocketSlashCommand command = commandPairs[component.User.Id];
            ServerData guildData = ActiveData.GetGuildData(command.GetGuildID());

            await command.ModifyOriginalResponseAsync(message =>
            {
                message.Content = $"Alright I got that {guildData.RandomEmote(EmoteType.Hype)}. Now tell me the day, please: \n-# If your birthday is after the 24th, please select the \"More days\" option.";
                message.Components = new ComponentBuilder().WithSelectMenu(SelectDayMenuBuilder(data)).Build();
            });
        }

        private async Task SelectDay(SocketMessageComponent component)
        {
            if (component.Data.CustomId != "Day-select1") return;
            await component.DeferAsync(true);

            DiscordClient.Client.SocketClient.SelectMenuExecuted -= SelectDay;

            string data = string.Join(",", component.Data.Values);
            string[] split = data.Split('_');
            int month = int.Parse(split[1]);
            if (split[0] == "More")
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
            bool result = await AddBirthdayDate(day, month, component.User.Id);
            if (!result)
            {
                throw new CommandHandlerException($"Response for {component.User.Id} was too old!");
            }
        }
    }
}
