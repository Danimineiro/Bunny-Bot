using DataLayer.Components.Services;
using DataLayer.Components.Services.Birthdays;
using DataLayer.Components.Services.Commands;
using DataLayer.Components.Services.Guild;
using DataLayer.Model.Guilds.Emotes;
using DataLayer.Model.Guilds.Generic;
using DataLayer.Utils;
using Discord;
using Discord.Rest;
using Discord.WebSocket;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

namespace DiscordBot.Services;

public class AddBirthdayMenuHandler : IAddBirthdayMenuHandler, IServiceInitializable
{
    private const string DAY_SELECT = nameof(DAY_SELECT);
    private const string DAY_SELECT_SECOND = nameof(DAY_SELECT_SECOND);

    private const string MONTH_SELECT = nameof(MONTH_SELECT);
    private const string LATER_DAYS_BUTTON = nameof(LATER_DAYS_BUTTON);
    private const string EARLIER_DAYS_BUTTON = nameof(EARLIER_DAYS_BUTTON);
    private const string COMMAND_NAME_BIRTHDAY = "birthday";
    private const string SUBCOMMAND = "add";

    private const string LogNameShort = "bday_set";
    public const string CommandName = $"{COMMAND_NAME_BIRTHDAY} {SUBCOMMAND}";

    private static ConcurrentDictionary<InteractionKey, ActiveInteractionContext> ActiveInteractions { get; } = [];

    private IDiscordClientLogger Logger { get; }
    private IGlobalUserService Users { get;}
    private IReactionEmoteService Reactions { get; }
    private DiscordSocketClient Client { get; }
    private IBirthdayService Birthdays { get; }
    private ICommandInformationService Commands { get; }

    public AddBirthdayMenuHandler(IDiscordClientLogger logger, IGlobalUserService users, IReactionEmoteService reactions, DiscordSocketClient client, IBirthdayService birthdays, ICommandInformationService infoService)
    {
        Logger = logger;
        Users = users;
        Reactions = reactions;
        Client = client;
        Birthdays = birthdays;
        Commands = infoService;

        client.SelectMenuExecuted += MonthSelected;
        client.SelectMenuExecuted += DaySelected;
        client.ButtonExecuted += ButtonPressed;
    }

    public void AddContext(ulong userId, ulong guildId)
    {
        ActiveInteractions.TryAdd(new(userId, guildId), new(userId, guildId));
    }

    private async Task MonthSelected(SocketMessageComponent component)
    {
        if (component.Data.CustomId is not MONTH_SELECT) return;

        if (!TryGetContext(component, out ActiveInteractionContext? context))
        {
            await RespondWrongUser(component);
            return;
        }

        int month = int.Parse(component.Data.Values.First());
        context.SelectedMonth = month;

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

    private async Task DaySelected(SocketMessageComponent component)
    {
        if (component.Data.CustomId is not DAY_SELECT) return;

        if (!TryGetContext(component, out ActiveInteractionContext? context))
        {
            await RespondWrongUser(component);
            return;
        }

        if (component.CreatedAt.AddMinutes(15) <= DateTimeOffset.Now)
        {
            await component.Message.DeleteAsync();
            await component.RespondAsync("That interaction was too old. Please restart.", ephemeral: true);
            return;
        }

        if (context.SelectedMonth is not int month) return;

        int day = int.Parse(component.Data.Values.First());
        await AddBirthdayDate(day, month, component.User.Id, component);
    }

    private async Task ButtonPressed(SocketMessageComponent component)
    {
        if (component.Data.CustomId is not (LATER_DAYS_BUTTON or EARLIER_DAYS_BUTTON)) return;

        if (!TryGetContext(component, out ActiveInteractionContext? context))
        {
            await RespondWrongUser(component);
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
        AddDayOptions(context.SelectedMonth ?? 1, dayMenuBuilder, earlierPressed);

        SetButtonDisabled(builders, EARLIER_DAYS_BUTTON, earlierPressed);
        SetButtonDisabled(builders, LATER_DAYS_BUTTON, !earlierPressed);

        await component.UpdateAsync(message =>
        {
            message.Components = componentsBuilder.Build();
        });
    }

    #region Helper
    private static bool TryGetContext(SocketMessageComponent component, [NotNullWhen(true)] out ActiveInteractionContext? context)
    {
        ulong userId = component.User.Id;
        ulong guildId = component.GetGuildId();

        if (ActiveInteractions.TryGetValue(new(userId, guildId), out context))
        {
            return context.UserId == userId && context.GuildId == guildId;
        }

        context = null;
        return false;
    }

    private static async Task RespondWrongUser(SocketMessageComponent component)
    {
        if (component.HasResponded) return;
        await component.RespondAsync("You are not the user this interaction was spawned by.", ephemeral: true);
    }

    public static void AddDayOptions(int month, SelectMenuBuilder dayBuilder, bool earlyOptions)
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
        await component.DeferAsync();
        await component.DeleteOriginalResponseAsync();

        ulong guildId = component.GetGuildId();
        SocketGuild socketGuild = Client.GetGuild(guildId);
        SocketGuildUser socketUser = socketGuild.GetUser(userId);

        SocketApplicationCommand command = await Commands.GetCommandWithName(COMMAND_NAME_BIRTHDAY);
        string commandMention = command.GetMention(SUBCOMMAND);

        EmbedBuilder embed = new()
        {
            Author = new()
            {
                Name = socketUser.DisplayName,
                IconUrl = socketUser.GetDisplayAvatarUrl()
            },
            Color = await Birthdays.GetRandomColor(guildId),
            Title = "Birthday information",
            Description = $"{component.User.Mention}, your birthday has been set to the *{FormatHelper.ToOrdinal(day)} of {FormatHelper.GetMonthName(month)}!*",
            Footer = new() { IconUrl = Reactions.RandomEmote(guildId, EmoteType.Heart).Url, Text = $"Are you excited for it?" }
        };

        await component.Channel.SendMessageAsync(embed: embed.Build());
        await component.Channel.SendMessageAsync($"-# {socketUser.DisplayName} used {commandMention}");

        await Birthdays.SetUserBirthday(guildId, userId, day, month);
        await Users.AddServicePresence(userId, guildId, ServicePresence.BirthdayModule);
        await Logger.Log("Someone added their b-day!", source: LogNameShort);

        ActiveInteractions.TryRemove(new(userId, guildId), out _);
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

    public static SelectMenuBuilder CreateMonthBuilder()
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

    public static SelectMenuBuilder CreateDayBuilder(int month)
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
    #endregion Helper

    private readonly record struct InteractionKey(ulong UserId, ulong GuildId);

    private record ActiveInteractionContext(ulong UserId, ulong GuildId, int? SelectedMonth = null)
    {
        public int? SelectedMonth { get; set; } = SelectedMonth;
    }
}
