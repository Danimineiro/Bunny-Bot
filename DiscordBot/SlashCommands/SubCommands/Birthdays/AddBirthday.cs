using DataLayer;
using DataLayer.Components;
using DataLayer.Model;
using DataLayer.Model.GlobalData;
using DataLayer.Model.ServiceModules.Birthdays;
using DataLayer.Model.ServiceModules.Emotes;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Concurrent;

namespace DiscordBot.SlashCommands.SubCommands.Birthdays;

internal class AddBirthday : ISubCommand
{
    private static IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private static IGlobalUserService UserService { get; } = Program.Services.GetRequiredService<IGlobalUserService>();
    private static IReactionEmoteService ReactionEmoteService { get; } = Program.Services.GetRequiredService<IReactionEmoteService>();
    private static DiscordSocketClient DiscordClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();
    private IGuildDataService ServerDataService { get; } = Program.Services.GetRequiredService<IGuildDataService>();


    private static readonly ConcurrentDictionary<ulong, SocketSlashCommand> commandPairs = [];
    public string CommandName { get; } = "add";
    public string LogNameShort { get; } = "bday_set";
    public PostCommandAction PostCommandAction { get; } = PostCommandAction.DoNothing;
    public ServicePresence AssociatedPresence { get; } = ServicePresence.None;

    private SelectMenuBuilder? builder = null;
    private SelectMenuBuilder SelectMenuBuilder => builder ??= CreateBuilder();

    private SelectMenuBuilder CreateBuilder()
    {
        DiscordClient.SelectMenuExecuted += SelectMenuMonth;

        builder = new SelectMenuBuilder()
        {
            Placeholder = "Month",
            CustomId = "Month-select",
            MinValues = 1,
            MaxValues = 1
        };

        for (int month = 1; month <= 12; month++)
        {
            string monthName = FormatHelper.GetMonthName(month);

            builder.AddOption(monthName, month.ToString());
        }

        return builder;
    }

    private SelectMenuBuilder SelectDayMenuBuilder(int month)
    {
        DiscordClient.SelectMenuExecuted += SelectDay;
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

        ulong guildId = command.GetGuildId(); //Fail early if it can't be found here
        string newMessage = $"{command.User.Mention}, your birthday has been set to the *{FormatHelper.ToOrdinal(day)} of {FormatHelper.GetMonthName(month)}!*";

        await command.DeleteOriginalResponseAsync();

        SocketGuild socketGuild = DiscordClient.GetGuild(guildId);
        SocketGuildUser socketUser = socketGuild.GetUser(userID);
        GuildData data = ServerDataService.GetGuildData(guildId);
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
            Footer = new() { IconUrl = ReactionEmoteService.RandomEmote(guildId, EmoteType.Sad).Url, Text = $"Are you excited for it?" }
        };

        await command.Channel.SendMessageAsync(embed: embed.Build());

        ServerDataService.AddOrCreateBirthdayEntryInGuild(month, day, guildId, userID);

        await ServerDataService.SaveServerData(guildId);
        
        await UserService.AddServicePresence(userID, guildId, ServicePresence.BirthdayModule);
        await DiscordClientLogger.Log("Someone added their b-day!", source: LogNameShort);
        return true;
    }

    private static bool CheckIfTimeForResponsePassed(SocketSlashCommand command) => command.CreatedAt.AddMinutes(15) >= DateTimeOffset.Now;

    private async Task SelectMoreDay(SocketMessageComponent component)
    {
        if (component.Data.CustomId != "Day-select2") return;
        await component.DeferAsync(true);
        DiscordClient.SelectMenuExecuted -= SelectMoreDay;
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
        ulong guildId = command.GetGuildId();
        GuildData guildData = ServerDataService.GetGuildData(guildId);

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content = $"Alright I got that {ReactionEmoteService.RandomEmote(guildId, EmoteType.Hype)}. Now tell me the day, please: \n-# If your birthday is after the 24th, please select the \"More days\" option.";
            message.Components = new ComponentBuilder().WithSelectMenu(SelectDayMenuBuilder(data)).Build();
        });
    }

    private async Task SelectDay(SocketMessageComponent component)
    {
        if (component.Data.CustomId != "Day-select1") return;
        await component.DeferAsync(true);

        DiscordClient.SelectMenuExecuted -= SelectDay;

        string data = string.Join(",", component.Data.Values);
        string[] split = data.Split('_');
        int month = int.Parse(split[1]);
        if (split[0] == "More")
        {
            //Add more days action to listener
            DiscordClient.SelectMenuExecuted += SelectMoreDay;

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
