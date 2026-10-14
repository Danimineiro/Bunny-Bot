using DataLayer;
using DataLayer.Components.Services;
using DataLayer.Components.Services.Commands;
using DataLayer.Components.Services.Guild;
using DataLayer.Model.Guilds.AutoRemove;
using DataLayer.Model.Guilds.Emotes;
using DataLayer.Model.Guilds.Generic;
using DataLayer.Model.Guilds.UserLogs;
using DataLayer.Utils;
using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace DiscordBot.SlashCommands.SubCommands.Settings.AutoRemoveSettings;

public class LoggingAutoRemove : IInjectableCommand<LoggingAutoRemove>
{
    private const int LOGGING_TYPE_SELECT_ID = 42;
    private const int LOGGING_CHANNEL_SELECT_ID = 43;

    private const string LOGGING_AUTO_REMOVE_LOGGING_TYPE_SELECT_MENU = nameof(LOGGING_AUTO_REMOVE_LOGGING_TYPE_SELECT_MENU);
    private const string LOGGING_AUTO_REMOVE_CHANNEL_SELECT_MENU = nameof(LOGGING_AUTO_REMOVE_CHANNEL_SELECT_MENU);
    private const string LOGGING_AUTO_REMOVE_BANNING_TAG_SELECT_MENU = nameof(LOGGING_AUTO_REMOVE_BANNING_TAG_SELECT_MENU);
    private const string LOGGING_AUTO_REMOVE_KICKING_TAG_SELECT_MENU = nameof(LOGGING_AUTO_REMOVE_KICKING_TAG_SELECT_MENU);
    private const string LOGGING_AUTO_REMOVE_WARNING_TAG_SELECT_MENU = nameof(LOGGING_AUTO_REMOVE_WARNING_TAG_SELECT_MENU);

    private const string LOGGING_AUTO_REMOVE_SAVE_BUTTON = nameof(LOGGING_AUTO_REMOVE_SAVE_BUTTON);
    private const string LOGGING_AUTO_REMOVE_DISCARD_BUTTON = nameof(LOGGING_AUTO_REMOVE_DISCARD_BUTTON);

    private const string LOGGING_AUTO_REMOVE_REMOVE_FORUM_TAG = nameof(LOGGING_AUTO_REMOVE_REMOVE_FORUM_TAG);

    private const string COMMAND_NAME_SETTINGS = "settings";
    private const string SUB_COMMAND_NAME_AUTO_REMOVE_STATUS = "auto_remove status";

    private const string LogNameShort = "AutoRmLogging";
    public static string CommandName => "settings auto_remove logging";

    private DiscordDbContext DbContext { get; }
    private DiscordSocketClient Client { get; }
    private IDiscordClientLogger Logger { get; }
    private IReactionEmoteService Emotes { get; }
    private ICommandInformationService Commands { get; }

    private static ConcurrentDictionary<ulong, UserContext> UserContexts { get; } = [];

    public LoggingAutoRemove(DiscordDbContext dbContext, DiscordSocketClient client, IDiscordClientLogger logger, IReactionEmoteService emotes, ICommandInformationService commands)
    {
        DbContext = dbContext;
        Client = client;
        Logger = logger;
        Emotes = emotes;
        Commands = commands;

        client.SelectMenuExecuted += SelectMenuExecuted_LoggingType;
        client.SelectMenuExecuted += SelectMenuExecuted_Channel;
        client.SelectMenuExecuted += SelectMenuExecuted_TagSelect;

        client.ButtonExecuted += ButtonExecuted_Save;
        client.ButtonExecuted += ButtonExecuted_Discard;
    }

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        ulong guildId = command.GetGuildId();

        AutoRemovalSettings settings = await DbContext.GetOrCreateAutoRemovalSettings(guildId);
        SocketGuild guild = Client.GetGuild(guildId);
        SocketGuildChannel? channel = guild.GetChannel(settings.AutoRemoveLoggingChannel);

        string loggingChannelMention = GetLoggingChannelMention(settings.AutoRemoveLoggingChannel, channel);
        StringBuilder content = new(CreateGenericStatusContent(settings.LoggingType, loggingChannelMention));
        await AppendForumTagInfo(guildId, settings, content);

        ComponentBuilderV2 builder = InteractionHelper.CreateSuccessMessageComponentBuilder("Auto removal logging status", content.ToString());
        ContainerBuilder containerBuilder = (ContainerBuilder)builder.Components[0];

        Emoji disabled = Emoji.Parse(":x:");
        Emoji memo = Emoji.Parse(":memo:");

        List<SelectMenuOptionBuilder> loggingTypeOptions = [
            new ("Disabled", nameof(AutoRemoveLoggingType.Disabled), "No extra logging will be done.", disabled, AutoRemoveLoggingType.Disabled == settings.LoggingType),
            new ("Chat message", nameof(AutoRemoveLoggingType.ChatMessage), "The bot will send chat messages when a member is removed.", memo, AutoRemoveLoggingType.ChatMessage == settings.LoggingType),
            new ("Forum post", nameof(AutoRemoveLoggingType.ForumPost), "The bot will create a forum post when a member is removed.", memo, AutoRemoveLoggingType.ForumPost == settings.LoggingType)
        ];

        SelectMenuBuilder loggingTypeSelectMenuBuilder = new SelectMenuBuilder()
            .WithCustomId(LOGGING_AUTO_REMOVE_LOGGING_TYPE_SELECT_MENU)
            .WithId(LOGGING_TYPE_SELECT_ID)
            .WithType(ComponentType.SelectMenu)
            .WithOptions(loggingTypeOptions);

        SelectMenuBuilder channelSelectMenuBuilder = new SelectMenuBuilder()
            .WithCustomId(LOGGING_AUTO_REMOVE_CHANNEL_SELECT_MENU)
            .WithId(LOGGING_CHANNEL_SELECT_ID)
            .WithType(ComponentType.ChannelSelect)
            .WithChannelTypes(ChannelType.Text, ChannelType.Forum);

        if (channel is not null)
        {
            channelSelectMenuBuilder.WithDefaultValues(new SelectMenuDefaultValue(channel.Id, SelectDefaultValueType.Channel));
        }

        containerBuilder.WithSeparator()
            .WithActionRow(builder => builder.WithSelectMenu(loggingTypeSelectMenuBuilder))
            .WithActionRow(builder => builder.WithSelectMenu(channelSelectMenuBuilder))
            .WithActionRow(builder => builder
                .WithButton("Save", LOGGING_AUTO_REMOVE_SAVE_BUTTON, ButtonStyle.Primary)
                .WithButton("Discard changes", LOGGING_AUTO_REMOVE_DISCARD_BUTTON, ButtonStyle.Secondary));

        GuildForumTag[] banningTags = await GetRemovalForumTags(guildId, AccessRestriction.Banned);
        GuildForumTag[] kickingTags = await GetRemovalForumTags(guildId, AccessRestriction.Kicked);
        GuildForumTag[] warningTags = await GetRemovalForumTags(guildId, AccessRestriction.Warned);

        UserContext context = new(command.User.Id, guildId)
        {
            LoggingChannelId = settings.AutoRemoveLoggingChannel,
            LoggingType = settings.LoggingType,
            ForumTagIdsBanning = [.. banningTags.Select(tag => tag.ForumTagId)],
            ForumTagIdsKicking = [.. kickingTags.Select(tag => tag.ForumTagId)],
            ForumTagIdsWarning = [.. warningTags.Select(tag => tag.ForumTagId)],
        };

        UserContexts[command.User.Id] = context;

        await AddOrRemoveTagComponents(context, guild, containerBuilder);
        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Flags = MessageFlags.ComponentsV2 | MessageFlags.Ephemeral;
            message.Components = builder.Build();
        });
    }

    private async Task<GuildForumTag[]> GetRemovalForumTags(ulong guildId, AccessRestriction restrictionType)
    {
        GuildForumTag[] banningTags = await DbContext.GuildForumTags
            .Where(tag => tag.Guild.Id == guildId)
            .Where(tag => tag.TagRestriction == restrictionType)
            .ToArrayAsync();

        return banningTags;
    }

    private async Task ButtonExecuted_Save(SocketMessageComponent component)
    {
        if (component.Data.CustomId is not LOGGING_AUTO_REMOVE_SAVE_BUTTON) return;
        if (component.GuildId is not ulong guildId) return;
        if (!UserContexts.TryGetValue(component.User.Id, out UserContext? context)) return;
        if (context.GuildId != guildId) return;

        Emote happyEmote_save = Emotes.RandomEmote(guildId, EmoteType.Happy);

        SocketGuild guild = Client.GetGuild(guildId);
        SocketGuildChannel? channel = guild.GetChannel(context.LoggingChannelId);

        // Validate inputs
        switch (context.LoggingType)
        {
            case AutoRemoveLoggingType.ChatMessage:
                if (channel.ChannelType is not ChannelType.Text)
                {
                    await component.RespondAsync("The channel given is not a text channel and may not be used with the chat message option.", flags: MessageFlags.Ephemeral);
                    return;
                }

                break;

            case AutoRemoveLoggingType.ForumPost:
                if (channel.ChannelType is not ChannelType.Forum)
                {
                    await component.RespondAsync("The channel given is not a forum channel and may not be used with the forum post option.", flags: MessageFlags.Ephemeral);
                    return;
                }

                break;
        }

        await component.DeferAsync(true);
        if (!await DiscordDbContext.DbContextSemaphore.WaitAsync(1000))
        {
            await Logger.LogWarning($"Failed to save settings for guild: {guildId}.", LogNameShort);
            await component.User.SendMessageAsync("Something went wrong while trying to save your settings. Please try to press the save button again or contact the developers.");
            return;
        }

        try
        {
            AutoRemovalSettings settings = await DbContext.AutoRemovalSettings.FirstAsync(entry => entry.Guild.Id == guild.Id);
            settings.AutoRemoveLoggingChannel = context.LoggingChannelId;
            settings.LoggingType = context.LoggingType;

            await DbContext.GuildForumTags
                .Where(tag => tag.Guild.Id == guildId)
                .ExecuteDeleteAsync();

            if (CanAddTags(context, guild, out _))
            {
                IEnumerable<GuildForumTag> banningTags = context.ForumTagIdsBanning
                    .Where(id => id is not 0L)
                    .Select(banningTagId => new GuildForumTag(banningTagId) { Guild = settings.Guild, TagRestriction = AccessRestriction.Banned });

                IEnumerable<GuildForumTag> kickingTags = context.ForumTagIdsKicking
                    .Where(id => id is not 0L)
                    .Select(kickingTagId => new GuildForumTag(kickingTagId) { Guild = settings.Guild, TagRestriction = AccessRestriction.Kicked });

                IEnumerable<GuildForumTag> warningTags = context.ForumTagIdsWarning
                    .Where(id => id is not 0L)
                    .Select(kickingTagId => new GuildForumTag(kickingTagId) { Guild = settings.Guild, TagRestriction = AccessRestriction.Warned });

                DbContext.GuildForumTags.AddRange([.. banningTags, .. kickingTags, .. warningTags]);
            }

            await DbContext.SaveChangesAsync();
            await Logger.LogInformation($"The auto removal logging settings for guild with id: {guildId} were adjusted by user with id: {component.User.Id}", LogNameShort);

            string loggingChannelMention = GetLoggingChannelMention(context.LoggingChannelId, channel);
            StringBuilder content = new(CreateGenericStatusContent(settings.LoggingType, loggingChannelMention));
            await AppendForumTagInfo(guildId, settings, content);

            ComponentBuilderV2 builder = InteractionHelper.CreateSuccessMessageComponentBuilder("Auto removal logging status", content.ToString());
            ContainerBuilder containerBuilder = (ContainerBuilder)builder.Components[0];

            SocketApplicationCommand command = await Commands.GetCommandWithName(COMMAND_NAME_SETTINGS);
            string commandMention = command.GetMention(SUB_COMMAND_NAME_AUTO_REMOVE_STATUS);

            containerBuilder.WithSeparator()
                .WithTextDisplay($"-# Settings successfully saved.\nCheck out {commandMention} for more information.");

            await component.ModifyOriginalResponseAsync(message =>
            {
                message.Flags = MessageFlags.ComponentsV2 | MessageFlags.Ephemeral;
                message.Components = builder.Build();
            });
        }
        finally
        {
            DiscordDbContext.DbContextSemaphore.Release();
        }
    }

    private async Task ButtonExecuted_Discard(SocketMessageComponent component)
    {
        if (component.Data.CustomId is not LOGGING_AUTO_REMOVE_DISCARD_BUTTON) return;
        if (component.GuildId is not ulong guildId) return;
        if (!UserContexts.TryGetValue(component.User.Id, out UserContext? context)) return;
        if (context.GuildId != guildId) return;

        await component.DeferAsync(true);

        ComponentBuilderV2 builder = InteractionHelper.CreateSuccessMessageComponentBuilder("Auto removal logging status", "-# Changes discarded.");

        await component.ModifyOriginalResponseAsync(message =>
        {
            message.Flags = MessageFlags.ComponentsV2 | MessageFlags.Ephemeral;
            message.Components = builder.Build();
        });
    }

    private async Task SelectMenuExecuted_LoggingType(SocketMessageComponent component)
    {
        if (component.Data.CustomId is not LOGGING_AUTO_REMOVE_LOGGING_TYPE_SELECT_MENU) return;
        if (component.GuildId is not ulong guildId) return;
        if (!Enum.TryParse(component.Data.Values.FirstOrDefault(), out AutoRemoveLoggingType loggingType)) return;
        if (!UserContexts.TryGetValue(component.User.Id, out UserContext? context)) return;
        if (context.GuildId != guildId) return;

        await component.DeferAsync(true);
        context.LoggingType = loggingType;

        SocketGuild guild = Client.GetGuild(guildId);
        ContainerBuilder builder = component.GetContainerBuilder(out ComponentBuilderV2 components);

        if (!await AddOrRemoveTagComponents(context, guild, builder)) return;
        ResetBuilderDefaults(context, builder);

        await component.ModifyOriginalResponseAsync(message => message.Components = components.Build());
    }

    private async Task SelectMenuExecuted_Channel(SocketMessageComponent component)
    {
        if (component.Data.CustomId is not LOGGING_AUTO_REMOVE_CHANNEL_SELECT_MENU) return;
        if (component.GuildId is not ulong guildId) return;
        if (component.Data.Channels.FirstOrDefault() is not SocketChannel socketChannel) return;
        if (!UserContexts.TryGetValue(component.User.Id, out UserContext? context)) return;
        if (context.GuildId != guildId) return;

        await component.DeferAsync(true);

        context.LoggingChannelId = socketChannel.Id;

        SocketGuild guild = Client.GetGuild(guildId);
        ContainerBuilder builder = component.GetContainerBuilder(out ComponentBuilderV2 components);

        if (guild.GetTextChannel(context.LoggingChannelId) is not null)
        {
            context.LoggingType = AutoRemoveLoggingType.ChatMessage;
        }

        if (guild.GetForumChannel(context.LoggingChannelId) is not null)
        {
            context.LoggingType = AutoRemoveLoggingType.ForumPost;
        }

        if (!await AddOrRemoveTagComponents(context, guild, builder)) return;
        ResetBuilderDefaults(context, builder);

        await component.ModifyOriginalResponseAsync(message => message.Components = components.Build());
    }

    private async Task SelectMenuExecuted_TagSelect(SocketMessageComponent component)
    {
        string subString = component.Data.CustomId[..^2];

        bool isValid = subString is LOGGING_AUTO_REMOVE_BANNING_TAG_SELECT_MENU
            or LOGGING_AUTO_REMOVE_KICKING_TAG_SELECT_MENU
            or LOGGING_AUTO_REMOVE_WARNING_TAG_SELECT_MENU;

        if (!isValid) return;
        if (component.GuildId is not ulong guildId) return;
        if (component.Data.Values.FirstOrDefault() is not string forumTagId) return;
        if (!UserContexts.TryGetValue(component.User.Id, out UserContext? context)) return;
        if (context.GuildId != guildId) return;

        await component.DeferAsync(true);

        int index = int.Parse(component.Data.CustomId[^1..]);

        List<ulong> listToModify = subString switch
        {
            LOGGING_AUTO_REMOVE_BANNING_TAG_SELECT_MENU => context.ForumTagIdsBanning,
            LOGGING_AUTO_REMOVE_KICKING_TAG_SELECT_MENU => context.ForumTagIdsKicking,
            LOGGING_AUTO_REMOVE_WARNING_TAG_SELECT_MENU => context.ForumTagIdsWarning,
            _ => throw new CommandHandlerException($"Substring of {subString} is invalid.")
        };

        if (forumTagId is LOGGING_AUTO_REMOVE_REMOVE_FORUM_TAG)
        {
            listToModify.RemoveAt(index);
        }
        else
        {
            listToModify[index] = ulong.Parse(forumTagId);
        }

        SocketGuild guild = Client.GetGuild(guildId);
        ContainerBuilder builder = component.GetContainerBuilder(out ComponentBuilderV2 components);
        await AddOrRemoveTagComponents(context, guild, builder);
        ResetBuilderDefaults(context, builder);

        await component.ModifyOriginalResponseAsync(message => message.Components = components.Build());
    }

    private static void ResetBuilderDefaults(UserContext context, ContainerBuilder builder)
    {
        SelectMenuBuilder channelSelectMenuBuilder = builder.FindComponentById<SelectMenuBuilder>(LOGGING_CHANNEL_SELECT_ID);
        channelSelectMenuBuilder.DefaultValues.Clear();

        if (context.LoggingType is AutoRemoveLoggingType.Disabled) return;
        channelSelectMenuBuilder.AddDefaultValue(context.LoggingChannelId, SelectDefaultValueType.Channel);

        SelectMenuBuilder typeSelectMenuBuilder = builder.FindComponentById<SelectMenuBuilder>(LOGGING_TYPE_SELECT_ID);
        foreach (SelectMenuOptionBuilder? option in typeSelectMenuBuilder.Options)
        {
            option.IsDefault = Enum.Parse<AutoRemoveLoggingType>(option.Value) == context.LoggingType;
        }
    }

    private static async Task<bool> AddOrRemoveTagComponents(UserContext context, SocketGuild guild, ContainerBuilder builder)
    {
        int startingComponentCount = builder.Components.Count;

        ActionRowBuilder saveDiscardButtons = (ActionRowBuilder)builder.Components[^1];
        builder.Components.Remove(saveDiscardButtons);

        // 4 = number of components sans the buttons or the tag selection components
        // This removes all components to be reset whenever tags are selected
        builder.Components = builder.Components[..4];

        if (!CanAddTags(context, guild, out SocketForumChannel? channel))
        {
            builder.WithActionRow(saveDiscardButtons);

            return startingComponentCount != builder.Components.Count;
        }

        const string description = "Causes the selected tag to be used when a forum post is made.";
        List<SelectMenuOptionBuilder> defaultOptions = [.. channel.Tags.Select(tag => new SelectMenuOptionBuilder(tag.Name, tag.Id.ToString(), description, tag.Emoji))];

        const string warningString = "__**The selected forum channel requires tags to be selected when making a post.**__";
        StringBuilder textDisplay = new StringBuilder()
            .AppendLine("### Forum Tag selection");

        if ((channel.Flags & ChannelFlags.RequireTag) == ChannelFlags.RequireTag)
        {
            textDisplay.AppendLine(warningString);
        }

        textDisplay.Append("Select tags to be used when creating a forum post about banning:");

        builder.WithSeparator()
            .WithTextDisplay(textDisplay.ToString());

        AddSavedOptions(context.ForumTagIdsBanning, builder, defaultOptions, LOGGING_AUTO_REMOVE_BANNING_TAG_SELECT_MENU);

        builder.WithTextDisplay("Select tags to be used when creating a forum post about kicking:");
        AddSavedOptions(context.ForumTagIdsKicking, builder, defaultOptions, LOGGING_AUTO_REMOVE_KICKING_TAG_SELECT_MENU);

        builder.WithTextDisplay("Select tags to be used when creating a forum post about warning:");
        AddSavedOptions(context.ForumTagIdsWarning, builder, defaultOptions, LOGGING_AUTO_REMOVE_WARNING_TAG_SELECT_MENU);

        builder.WithActionRow(saveDiscardButtons);

        return startingComponentCount != builder.Components.Count;
    }

    private static void AddSavedOptions(List<ulong> forumTagIds, ContainerBuilder builder, List<SelectMenuOptionBuilder> options, string idBaseString)
    {
        int selectionIndex = 0;
        foreach (ulong banningId in forumTagIds.Where(id => id is not 0L))
        {
            SelectMenuOptionBuilder? removalOption = null;
            List<SelectMenuOptionBuilder> optionsCopy = [.. options
                .Select(option =>
                {
                    bool isDefault = ulong.TryParse(option.Value, out ulong optionId) && optionId == banningId;
                    option = new SelectMenuOptionBuilder(option.Label, option.Value, option.Description, option.Emote, isDefault);
                    removalOption = new SelectMenuOptionBuilder($"Remove {option.Label}", LOGGING_AUTO_REMOVE_REMOVE_FORUM_TAG, "Removes the selected forum tag.", Emoji.Parse(":x:"));

                    return option;
                })
            ];

            if (removalOption is not null) optionsCopy.Insert(0, removalOption);

            builder.WithActionRow(row => row.WithSelectMenu(idBaseString + $"_{selectionIndex++}", optionsCopy));
        }

        // because we refer to exact ids when modifying, the entry must exist
        forumTagIds.Add(0L);
        builder.WithActionRow(row => row.WithSelectMenu(idBaseString + $"_{selectionIndex++}", options));
    }

    private static bool CanAddTags(UserContext context, SocketGuild guild, [NotNullWhen(true)] out SocketForumChannel? channel)
    {
        channel = null;

        if (context.LoggingType is not AutoRemoveLoggingType.ForumPost) return false;
        if ((channel = guild.GetForumChannel(context.LoggingChannelId)) is null) return false;

        return true;
    }

    private async Task AppendForumTagInfo(ulong guildId, AutoRemovalSettings settings, StringBuilder content)
    {
        GuildForumTag[] forumTags = await DbContext.GuildForumTags
            .Where(tag => tag.Guild.Id == guildId)
            .ToArrayAsync();

        if (forumTags.Length == 0) return;
        await AppendForumTagInfoCore(guildId, settings, content, forumTags);
    }

    private async Task AppendForumTagInfoCore(ulong guildId, AutoRemovalSettings settings, StringBuilder contentBuilder, GuildForumTag[] forumTags)
    {
        contentBuilder.AppendLine()
            .AppendLine();

        SocketGuild guild = Client.GetGuild(guildId);
        if (guild.GetForumChannel(settings.AutoRemoveLoggingChannel) is not SocketForumChannel forumChannel)
        {
            contentBuilder.AppendLine("Forum tags have been supplied for use, but the channel set isn't a forum channel.");
            return;
        }

        IEnumerable<GuildForumTag> banningTags = forumTags
            .Where(tag => tag.ForumTagId is not 0L)
            .Where(tag => tag.TagRestriction == AccessRestriction.Banned);

        bool newLineNeeded = false;
        if (banningTags.Any())
        {
            contentBuilder.AppendLine("**Forum tags used when banning:**");
            await CompileTagsToString(contentBuilder, banningTags, guild, forumChannel);
            newLineNeeded = true;
        }

        IEnumerable<GuildForumTag> kickingTags = forumTags
            .Where(tag => tag.ForumTagId is not 0L)
            .Where(tag => tag.TagRestriction == AccessRestriction.Kicked);

        if (kickingTags.Any())
        {
            if (newLineNeeded) contentBuilder.AppendLine();
            contentBuilder.AppendLine("**Forum tags used when kicking:**");
            await CompileTagsToString(contentBuilder, kickingTags, guild, forumChannel);
        }

        IEnumerable<GuildForumTag> warningTags = forumTags
            .Where(tag => tag.ForumTagId is not 0L)
            .Where(tag => tag.TagRestriction == AccessRestriction.Warned);

        if (warningTags.Any())
        {
            if (newLineNeeded) contentBuilder.AppendLine();
            contentBuilder.AppendLine("**Forum tags used when warning:**");
            await CompileTagsToString(contentBuilder, warningTags, guild, forumChannel);
        }
    }

    private static async Task CompileTagsToString(StringBuilder builder, IEnumerable<GuildForumTag> forumTags, SocketGuild guild, SocketForumChannel forumChannel)
    {
        foreach (GuildForumTag forumTag in forumTags)
        {
            ForumTag tag = forumChannel.Tags.FirstOrDefault(tag => tag.Id == forumTag.ForumTagId);
            if (tag.Id == 0L) continue;

            switch (tag.Emoji)
            {
                case Emote emote:
                    // the emote name can be missing if we don't grab it from the guild again
                    builder.Append("-# - ")
                        .Append(await guild.GetEmoteAsync(emote.Id))
                        .Append(' ');
                    break;

                case Emoji emoji:
                    builder.Append("-# - ")
                        .Append(emoji.Name)
                        .Append(' ');
                    break;
            }

            builder.Append(tag.Name);
        }
    }

    private static string CreateGenericStatusContent(AutoRemoveLoggingType loggingType, string loggingChannelMention) =>
        $"""
        **Current Settings:**
        Extra logging: {loggingType switch { AutoRemoveLoggingType.Disabled => ":x:", _ => ":white_check_mark:" }}
        {loggingChannelMention}
        """;

    private static string GetLoggingChannelMention(ulong loggingChannelId, SocketGuildChannel? channel) => loggingChannelId switch
    {
        0 => ":x: There is currently no channel set for extra logging.",
        _ => channel is not null ? $"Logging channel: {channel.Mention}" : "The channel, which was selected in the past, is missing or inaccessible to the bot."
    };

    private record UserContext(ulong UserId, ulong GuildId)
    {
        public AutoRemoveLoggingType LoggingType { get; set; } = AutoRemoveLoggingType.Disabled;
        public ulong LoggingChannelId { get; set; } = 0L;
        public List<ulong> ForumTagIdsBanning { get; init; } = [];
        public List<ulong> ForumTagIdsKicking { get; init; } = [];
        public List<ulong> ForumTagIdsWarning { get; init; } = [];
    }
}
