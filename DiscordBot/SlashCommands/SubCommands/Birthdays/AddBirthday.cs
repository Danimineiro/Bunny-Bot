using DataLayer;
using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using System.Collections.Concurrent;

namespace DiscordBot.SlashCommands.SubCommands.Birthdays;

internal class AddBirthday : IInjectableCommand<AddBirthday>
{
    private const string DAY_SELECT = nameof(DAY_SELECT);
    private const string DAY_SELECT_SECOND = nameof(DAY_SELECT_SECOND);

    private const string MONTH_SELECT = nameof(MONTH_SELECT);
    private const string LATER_DAYS_BUTTON = nameof(LATER_DAYS_BUTTON);
    private const string EARLIER_DAYS_BUTTON = nameof(EARLIER_DAYS_BUTTON);

    private const string LogNameShort = "bday_set";
    public static string CommandName => "birthday add";

    private IDiscordClientLogger Logger { get; }
    private IGlobalUserService Users { get; }
    private IReactionEmoteService Reactions { get; }
    private DiscordSocketClient Client { get; }
    private IBirthdayService Birthdays { get; }

    private static ConcurrentDictionary<InteractionKey, ActiveInteraction> ActiveInteractions { get; } = [];

    private SelectMenuBuilder MonthBuilder { get; } = CreateMonthBuilder();

    public AddBirthday(IDiscordClientLogger logger, IGlobalUserService users, IReactionEmoteService reactions, DiscordSocketClient client, IBirthdayService birthdays)
    {
        Logger = logger;
        Users = users;
        Reactions = reactions;
        Client = client;
        Birthdays = birthdays;

        client.SelectMenuExecuted += MonthSelected;
        client.SelectMenuExecuted += DaySelected;
        client.ButtonExecuted += ButtonPressed;
    }

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        const int JANUARY = 1;

        ulong userId = command.User.Id;
        ulong guildId = command.GetGuildId();

        await command.DeferAsync(true);

        ActionRowBuilder dayButtonRow = new ActionRowBuilder()
            .WithButton("Days 1 - 25", EARLIER_DAYS_BUTTON, disabled: true)
            .WithButton("Days 25 - 31", LATER_DAYS_BUTTON, disabled: true);

        SelectMenuBuilder dayBuilder = CreateDayBuilder(JANUARY);
        dayBuilder.IsDisabled = true;

        ContainerBuilder containerBuilder = new ContainerBuilder()
            .WithTextDisplay("Please enter your birthday.")
            .WithAccentColor(await Birthdays.GetRandomColor(guildId))
            .WithActionRow(new ActionRowBuilder().WithSelectMenu(MonthBuilder))
            .WithActionRow(new ActionRowBuilder().WithSelectMenu(dayBuilder))
            .WithActionRow(dayButtonRow);

        ComponentBuilderV2 components = new(containerBuilder);

        await command.FollowupAsync(components: components.Build());

        ActiveInteractions[new(userId, guildId)] = new(userId);
    }

    private async Task MonthSelected(SocketMessageComponent component)
    {
        if (component.Data.CustomId is not MONTH_SELECT) return;

        ulong userId = component.User.Id;
        ulong guildId = component.GetGuildId();

        if (!ActiveInteractions.TryGetValue(new(userId, guildId), out ActiveInteraction? interaction))
        {
            await component.RespondAsync("You are not the user this interaction was spawned by.", ephemeral: true);
            return;
        }

        int month = int.Parse(component.Data.Values.First());
        interaction.SelectedMonth = month;

        await component.UpdateAsync(message =>
        {
            ContainerBuilder containerBuilder = component.GetContainerBuilder(out ComponentBuilderV2 componentsBuilder);

            IMessageComponentBuilder[] builders = GetBuilders(containerBuilder);

            SetSelectedMonth(builders, month, true);
            SetButtonDisabled(builders, LATER_DAYS_BUTTON, false);
            SetButtonDisabled(builders, EARLIER_DAYS_BUTTON, true);

            message.Components = componentsBuilder.Build();
        });
    }

    private async Task ButtonPressed(SocketMessageComponent component)
    {
        if (component.Data.CustomId is not (LATER_DAYS_BUTTON or EARLIER_DAYS_BUTTON)) return;

        ulong userId = component.User.Id;
        ulong guildId = component.GetGuildId();

        if (!ActiveInteractions.TryGetValue(new(userId, guildId), out ActiveInteraction? interaction))
        {
            await component.RespondAsync("You are not the user this interaction was spawned by.", ephemeral: true);
            return;
        }

        bool earlierPressed = component.Data.CustomId is EARLIER_DAYS_BUTTON;

        ContainerBuilder containerBuilder = component.GetContainerBuilder(out ComponentBuilderV2 componentsBuilder);

        IMessageComponentBuilder[] builders = GetBuilders(containerBuilder);

        foreach (ButtonBuilder button in builders.OfType<ButtonBuilder>())
        {
            button.IsDisabled = button.CustomId is LATER_DAYS_BUTTON;
        }

        SelectMenuBuilder dayMenuBuilder = builders.OfType<SelectMenuBuilder>()
            .First(selectMenu => selectMenu.CustomId is DAY_SELECT);

        dayMenuBuilder.Options.Clear();
        AddDayOptions(interaction.SelectedMonth ?? 1, dayMenuBuilder, earlierPressed);

        SetButtonDisabled(builders, EARLIER_DAYS_BUTTON, earlierPressed);
        SetButtonDisabled(builders, LATER_DAYS_BUTTON, !earlierPressed);

        await component.UpdateAsync(message =>
        {
            message.Components = componentsBuilder.Build();
        });
    }

    private async Task DaySelected(SocketMessageComponent component)
    {
        if (component.Data.CustomId is not DAY_SELECT) return;

        ulong userId = component.User.Id;
        ulong guildId = component.GetGuildId();

        if (!ActiveInteractions.TryGetValue(new(userId, guildId), out ActiveInteraction? interaction))
        {
            await component.RespondAsync("You are not the user this interaction was spawned by.", ephemeral: true);
            return;
        }

        if (component.CreatedAt.AddMinutes(15) <= DateTimeOffset.Now)
        {
            await component.Message.DeleteAsync();
            await component.RespondAsync("That component was too old. Please restart.", ephemeral: true);
            return;
        }

        if (interaction.SelectedMonth is not int month) return;

        await component.DeferAsync(true);

        int day = int.Parse(component.Data.Values.First());
        await AddBirthdayDate(day, month, component.User.Id, component);
    }

    #region Helper
    private static SelectMenuBuilder CreateMonthBuilder()
    {
        SelectMenuBuilder builder = new()
        {
            Placeholder = "Select a month",
            CustomId = MONTH_SELECT,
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

    private static SelectMenuBuilder CreateDayBuilder(int month)
    {
        SelectMenuBuilder dayBuilder = new()
        {
            Placeholder = "Select your birthday",
            CustomId = DAY_SELECT,
            MinValues = 1,
            MaxValues = 1
        };

        AddDayOptions(month, dayBuilder, true);

        return dayBuilder;
    }

    private static void AddDayOptions(int month, SelectMenuBuilder dayBuilder, bool earlyOptions)
    {
        if (earlyOptions)
        {
            for (int i = 1; i <= SelectMenuBuilder.MaxOptionCount; i++)
            {
                dayBuilder.AddOption(i.ToString(), i.ToString());
            }

            return;
        }

        for (int i = SelectMenuBuilder.MaxOptionCount; i <= DateTime.DaysInMonth(2001, month); i++)
        {
            dayBuilder.AddOption(i.ToString(), i.ToString());
        }
    }

    private async Task AddBirthdayDate(int day, int month, ulong userId, SocketMessageComponent component)
    {
        ulong guildId = component.GuildId!.Value;
        string newMessage = $"{component.User.Mention}, your birthday has been set to the *{FormatHelper.ToOrdinal(day)} of {FormatHelper.GetMonthName(month)}!*";

        await component.DeleteOriginalResponseAsync();

        SocketGuild socketGuild = Client.GetGuild(guildId);
        SocketGuildUser socketUser = socketGuild.GetUser(userId);

        EmbedBuilder embed = new()
        {
            Author = new()
            {
                Name = socketUser.DisplayName,
                IconUrl = socketUser.GetDisplayAvatarUrl()
            },
            Color = await Birthdays.GetRandomColor(guildId),
            Title = "Birthday information",
            Description = newMessage,
            Footer = new() { IconUrl = Reactions.RandomEmote(guildId, EmoteType.Heart).Url, Text = $"Are you excited for it?" }
        };

        await component.Channel.SendMessageAsync(embed: embed.Build());
        await Birthdays.SetUserBirthday(guildId, userId, day, month);

        await Users.AddServicePresence(userId, guildId, ServicePresence.BirthdayModule);
        await Logger.Log("Someone added their b-day!", source: LogNameShort);
    }

    private static IMessageComponentBuilder[] GetBuilders(ContainerBuilder containerBuilder)
    {
        return [.. containerBuilder.Components
            .OfType<ActionRowBuilder>()
            .SelectMany(rowBuilder => rowBuilder.Components)];
    }

    private static void SetSelectedMonth(IMessageComponentBuilder[] builders, int month, bool earlyOptions)
    {
        SelectMenuBuilder monthBuilder = builders
            .OfType<SelectMenuBuilder>()
            .First(menu => menu.CustomId is MONTH_SELECT);

        foreach (SelectMenuOptionBuilder option in monthBuilder.Options)
        {
            option.IsDefault = int.Parse(option.Value) == month;
        }

        SelectMenuBuilder dayBuilder = builders
            .OfType<SelectMenuBuilder>()
            .First(menu => menu.CustomId is DAY_SELECT);

        dayBuilder.IsDisabled = false;
        dayBuilder.Options.Clear();
        AddDayOptions(month, dayBuilder, true);
    }

    private static void SetButtonDisabled(IMessageComponentBuilder[] builders, string buttonCustomId, bool enabled)
    {
        ButtonBuilder laterButton = builders
            .OfType<ButtonBuilder>()
            .First(button => button.CustomId.Equals(buttonCustomId, StringComparison.Ordinal));

        laterButton.IsDisabled = enabled;
    }
    #endregion Helper

    private readonly record struct InteractionKey(ulong UserId, ulong GuildId);

    private record ActiveInteraction(ulong UserId, int? SelectedMonth = null)
    {
        public int? SelectedMonth { get; set; } = SelectedMonth;
    }
}
