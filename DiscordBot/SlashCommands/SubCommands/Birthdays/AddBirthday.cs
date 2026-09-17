using DataLayer.Components.Services.Birthdays;
using DataLayer.Components.Services.Commands;
using DataLayer.Utils;
using Discord;
using Discord.WebSocket;
using DiscordBot.Services;

namespace DiscordBot.SlashCommands.SubCommands.Birthdays;

internal class AddBirthday(IBirthdayService birthdays, IAddBirthdayMenuHandler handler) : IInjectableCommand<AddBirthday>
{
    private const string DAY_SELECT = nameof(DAY_SELECT);
    private const string DAY_SELECT_SECOND = nameof(DAY_SELECT_SECOND);

    private const string MONTH_SELECT = nameof(MONTH_SELECT);
    private const string LATER_DAYS_BUTTON = nameof(LATER_DAYS_BUTTON);
    private const string EARLIER_DAYS_BUTTON = nameof(EARLIER_DAYS_BUTTON);

    private const string LogNameShort = "bday_set";
    public static string CommandName => "birthday add";

    private IBirthdayService Birthdays { get; } = birthdays;
    private IAddBirthdayMenuHandler Handler { get; } = handler;

    private SelectMenuBuilder MonthBuilder { get; } = AddBirthdayMenuHandler.CreateMonthBuilder();

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        const int JANUARY = 1;

        ulong userId = command.User.Id;
        ulong guildId = command.GetGuildId();

        await command.DeferAsync(true);

        ActionRowBuilder dayButtonRow = new ActionRowBuilder()
            .WithButton("Days 1 - 25", EARLIER_DAYS_BUTTON, disabled: true)
            .WithButton("Days 25 - 31", LATER_DAYS_BUTTON, disabled: true);

        SelectMenuBuilder dayBuilder = AddBirthdayMenuHandler.CreateDayBuilder(JANUARY);
        dayBuilder.IsDisabled = true;

        ContainerBuilder containerBuilder = new ContainerBuilder()
            .WithTextDisplay("Please enter your birthday.")
            .WithAccentColor(await Birthdays.GetRandomColor(guildId))
            .WithActionRow(new ActionRowBuilder().WithSelectMenu(MonthBuilder))
            .WithActionRow(new ActionRowBuilder().WithSelectMenu(dayBuilder))
            .WithActionRow(dayButtonRow);

        ComponentBuilderV2 components = new(containerBuilder);

        Handler.AddContext(userId, guildId);
        await command.FollowupAsync(components: components.Build());
    }
}
