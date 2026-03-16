using DataLayer;
using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.Rest;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.ComponentModel;

namespace DiscordBot.SlashCommands.SubCommands.Settings.AutoRemoveSettings;

public class ManageAutoRemove : ISubCommand
{
    private const string ROLE_SELECT_ID = "ManageAutoRemoveRoleSelect";
    private const string ROLE_REMOVE_TYPE = "RoleRemoveTypeSelect";
    private const string ROLE_BUTTON_ENABLE = nameof(ROLE_BUTTON_ENABLE);
    private const string ROLE_BUTTON_DISABLE = nameof(ROLE_BUTTON_DISABLE);
    private const string ROLE_BUTTON_SAVE = nameof(ROLE_BUTTON_SAVE);
    private const string ROLE_BUTTON_REMOVE = nameof(ROLE_BUTTON_REMOVE);

    private const string COMMAND_NAME_SETTINGS = "settings";
    private const string SUB_COMMAND_NAME_AUTO_REMOVE_STATUS = "auto_remove status";

    public string CommandName => "manage";
    public string LogNameShort => "AutoRmManage";

    public ServicePresence AssociatedPresence => ServicePresence.None;
    PostCommandAction ICommand.PostCommandAction => PostCommandAction.DoNothing;

    private static DiscordDbContext DbContext { get; } = Program.Services.GetRequiredService<DiscordDbContext>();
    private static DiscordSocketClient SocketClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();
    private static IDBDiscordGuildService GuildService { get; } = Program.Services.GetRequiredService<IDBDiscordGuildService>();
    private static ICommandInformationService CommandService { get; } = Program.Services.GetRequiredService<ICommandInformationService>();
    private IReactionEmoteService ReactionEmoteService { get; } = Program.Services.GetRequiredService<IReactionEmoteService>();
    private IDiscordClientLogger Logger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private static Dictionary<ulong, UserContext> UserContexts { get; } = [];

    public ManageAutoRemove()
    {
        SocketClient.SelectMenuExecuted += SelectMenuExecuted_RoleSelect;
        SocketClient.SelectMenuExecuted += SelectMenuExecuted_KickTypeSelect; ;
        SocketClient.ButtonExecuted += ButtonExecuted;
    }

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();

        UserContexts[command.User.Id] = new UserContext(command.User.Id, guildId);

        ActionRowBuilder actionRow = new ActionRowBuilder()
            .WithSelectMenu(ROLE_SELECT_ID, type: ComponentType.RoleSelect);

        ContainerBuilder containerBuilder = new ContainerBuilder()
            .WithAccentColor(Color.DarkOrange)
            .WithTextDisplay("### Manage auto removal settings")
            .WithActionRow(actionRow)
            .WithTextDisplay("-# The role that automatically marks users for removal.");

        ComponentBuilderV2 componentBuilder = new(containerBuilder);

        await command.FollowupAsync(components: componentBuilder.Build());
    }

    private async Task SelectMenuExecuted_RoleSelect(SocketMessageComponent component)
    {
        if (component.Data.CustomId is not ROLE_SELECT_ID) return;
        if (component.GuildId is not ulong guildId) return;
        if (!ulong.TryParse(component.Data.Values.FirstOrDefault(), out ulong roleId)) return;
        if (!UserContexts.TryGetValue(component.User.Id, out UserContext? context)) return;
        if (context.GuildId != guildId) return;

        await component.DeferAsync(true);

        ContainerBuilder builder = component.GetContainerBuilder(out ComponentBuilderV2 components);
        SocketRole role = SocketClient.GetGuild(guildId).GetRole(roleId);

        context.RoleId = roleId;

        Role_AutoRemovalCondition condition = await GetOrCreateConditionAsync(guildId, roleId);
        context.Enabled = condition.Enabled;
        context.AutoRemoveType = condition.AutoRemoveType;

        List<SelectMenuOptionBuilder> roleRemovalTypeOptions = [
            new SelectMenuOptionBuilder(nameof(AutoRemoveType.None), nameof(AutoRemoveType.None), "Disabled, won't remove target role from the server.", isDefault: condition.AutoRemoveType is AutoRemoveType.None),
            new SelectMenuOptionBuilder(nameof(AutoRemoveType.Kick), nameof(AutoRemoveType.Kick), "Kick, will kick target role from the server.", isDefault: condition.AutoRemoveType is AutoRemoveType.Kick),
            new SelectMenuOptionBuilder(nameof(AutoRemoveType.Ban), nameof(AutoRemoveType.Ban), "Ban, will ban target role from the server.", isDefault: condition.AutoRemoveType is AutoRemoveType.Ban),
        ];

        if (!builder.Components.OfType<SeparatorBuilder>().Any())
        {
            ActionRowBuilder removeSelectMenuRow = new ActionRowBuilder()
                .WithSelectMenu(ROLE_REMOVE_TYPE, roleRemovalTypeOptions);

            ActionRowBuilder buttonRow = new ActionRowBuilder()
                .WithButton("Enable", ROLE_BUTTON_ENABLE, ButtonStyle.Danger)
                .WithButton("Disable", ROLE_BUTTON_DISABLE, ButtonStyle.Primary)
                .WithButton("Save", ROLE_BUTTON_SAVE, ButtonStyle.Success)
                .WithButton("Remove", ROLE_BUTTON_REMOVE, ButtonStyle.Secondary);

            builder
                .WithSeparator()
                .WithActionRow(removeSelectMenuRow)
                .WithActionRow(buttonRow);

            await component.ModifyOriginalResponseAsync(message => message.Components = components.Build());
        }
    }

    private async Task SelectMenuExecuted_KickTypeSelect(SocketMessageComponent component)
    {
        if (component.Data.CustomId is not ROLE_REMOVE_TYPE) return;
        if (component.GuildId is not ulong guildId) return;
        if (!UserContexts.TryGetValue(component.User.Id, out UserContext? context)) return;
        if (context.GuildId != guildId) return;
        if (!Enum.TryParse(component.Data.Values.FirstOrDefault(), out AutoRemoveType removeType)) return;

        await component.DeferAsync(true);

        context.AutoRemoveType = removeType;
    }

    private async Task ButtonExecuted(SocketMessageComponent component)
    {
        if (component.Data.CustomId is not (ROLE_BUTTON_ENABLE or ROLE_BUTTON_DISABLE or ROLE_BUTTON_SAVE or ROLE_BUTTON_REMOVE)) return;
        if (component.GuildId is not ulong guildId) return;
        if (!UserContexts.TryGetValue(component.User.Id, out UserContext? context)) return;
        if (context.GuildId != guildId) return;

        await component.DeferAsync(true);

        context.Enabled = component.Data.CustomId switch
        {
            ROLE_BUTTON_ENABLE => true,
            ROLE_BUTTON_DISABLE => false,
            _ => context.Enabled
        };

        Color accentColor = Color.Default;
        string content = string.Empty;

        switch (component.Data.CustomId)
        {
            case ROLE_BUTTON_ENABLE:
                context.Enabled = true;
                return;

            case ROLE_BUTTON_DISABLE:
                context.Enabled = false;
                return;

            case ROLE_BUTTON_SAVE:
                Role_AutoRemovalCondition condition = await GetOrCreateConditionAsync(guildId, context.RoleId);
                condition.Enabled = context.Enabled;
                condition.AutoRemoveType = context.AutoRemoveType;

                bool tracked = DbContext.Entry(condition).State != EntityState.Detached;
                if (!tracked) DbContext.Add(condition);
                await DbContext.SaveChangesAsync();

                Emote happyEmote_save = ReactionEmoteService.RandomEmote(guildId, EmoteType.Happy);
                accentColor = Color.Green;
                content = $"""
                Successfully saved {happyEmote_save}!
                -# **Role**: <@&{context.RoleId}>
                -# **Removal type**: {context.AutoRemoveType}
                -# **Enabled**: {context.Enabled}
                """;

                await Logger.LogInformation($"User with Id: {component.User.Id} added or saved settings for role with Id: {context.RoleId} to the auto removal system for guild with Id: {guildId}.", LogNameShort);
                break;

            case ROLE_BUTTON_REMOVE:
                await DbContext.Role_AutoRemovalConditions
                    .Where(item => item.Guild.Id == guildId && item.TargetRoleId == context.RoleId)
                    .ExecuteDeleteAsync();

                Emote happyEmote_remove = ReactionEmoteService.RandomEmote(guildId, EmoteType.Happy);
                accentColor = Color.Orange;
                content = $"""
                The entry was successfully removed or the adding was canceled {happyEmote_remove}!
                -# **Role**: <@&{context.RoleId}>
                """;

                await Logger.LogInformation($"User with Id: {component.User.Id} removed role with Id: {context.RoleId} from the auto removal system for guild with Id: {guildId}.", LogNameShort);
                break;
        }

        SocketApplicationCommand command = await CommandService.GetCommandWithName(COMMAND_NAME_SETTINGS);        

        ComponentBuilderV2 builder = new ComponentBuilderV2()
            .WithContainer(builder =>
            {
                builder.WithTextDisplay(content)
                    .WithTextDisplay($"-# Use {command.GetMention(SUB_COMMAND_NAME_AUTO_REMOVE_STATUS)} to see if the system is enabled or not.")
                    .WithAccentColor(accentColor);
            });

        await component.ModifyOriginalResponseAsync(message =>
        {
            message.Flags = MessageFlags.ComponentsV2 | MessageFlags.Ephemeral;
            message.Components = builder.Build();
        });
    }

    private static async Task<Role_AutoRemovalCondition> GetOrCreateConditionAsync(ulong guildId, ulong roleId)
    {
        DiscordGuild guild = await GuildService.GetGuild(guildId);

        if (await DbContext.Role_AutoRemovalConditions
            .FirstOrDefaultAsync(item => item.Guild.Id == guild.Id && item.TargetRoleId == roleId) is not Role_AutoRemovalCondition condition)
        {
            condition = new Role_AutoRemovalCondition(roleId) { Guild = guild };
        }

        return condition;
    }

    private record UserContext(ulong UserId, ulong GuildId)
    {
        public ulong RoleId { get; set; } = 0L;
        public bool Enabled { get; set; } = false;
        public AutoRemoveType AutoRemoveType { get; set; } = AutoRemoveType.None;
    }
}
