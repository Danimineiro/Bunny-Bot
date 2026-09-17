using DataLayer;
using DataLayer.Components.Services.Commands;
using DataLayer.Components.Services.Guild;
using DataLayer.Model.Guilds.AutoRemove;
using DataLayer.Model.Guilds.Generic;
using DataLayer.Model.Guilds.RoleManagement.AutoRemoval;
using DataLayer.Utils;
using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;

namespace DiscordBot.SlashCommands.SubCommands.Settings.AutoRemoveSettings;

public class StatusAutoRemove(DiscordDbContext dbContext, DiscordSocketClient client, IGuildSettingsService guilds, ICommandInformationService commands) : IInjectableCommand<StatusAutoRemove>
{
    private const string LogNameShort = "AutoRmStatus";
    public static string CommandName => "settings auto_remove status";

    private const string COMMAND_NAME_SETTINGS = "settings";
    private const string SUB_COMMAND_NAME_AUTO_REMOVE_MANAGE = "auto_remove manage";
    private const string SUB_COMMAND_NAME_AUTO_REMOVE_LOGGING = "auto_remove logging";

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();

        IGuildSettings guildSettings = await guilds.GetReadonlyGuildSettingsAsync(guildId);

        bool canLogMessages = guildSettings.CanPostLogMessages(out _);
        bool isEnabled = await dbContext.AutoRemovalSettings.AnyAsync(settings => settings.Guild.Id == guildId && settings.AutoRemovalEnabled);

        AutoRemovalSettings settings = await dbContext.GetOrCreateAutoRemovalSettings(guildId);

        string extraLoggingEmote = settings.LoggingType switch
        {
            AutoRemoveLoggingType.ChatMessage or
            AutoRemoveLoggingType.ForumPost => ":memo:",
            _ => ":x:",
        };

        string content =
            $"""
            {canLogMessages.ToEmote()} Server Logging {canLogMessages.ToEnabledDisabled()}.
            {isEnabled.ToEmote()} Auto removal system {isEnabled.ToEnabledDisabled()}.
            {extraLoggingEmote} Extra logging: {settings.LoggingType switch { AutoRemoveLoggingType.Disabled => "Disabled", _ => "Enabled" }}.
            
            -# {client.GetGuild(guildId).CurrentUser.GuildPermissions.KickMembers.ToEmote()} Has permission to kick members.
            -# {client.GetGuild(guildId).CurrentUser.GuildPermissions.BanMembers.ToEmote()} Has permission to ban members.
            """;

        ComponentBuilderV2 builder = InteractionHelper.CreateSuccessMessageComponentBuilder("Auto removal system status", content);
        ContainerBuilder containerBuilder = (ContainerBuilder)builder.Components[0];

        SocketApplicationCommand settingsCommand = await commands.GetCommandWithName(COMMAND_NAME_SETTINGS);
        string manageCommandMention = settingsCommand.GetMention(SUB_COMMAND_NAME_AUTO_REMOVE_MANAGE);
        string loggingCommandMention = settingsCommand.GetMention(SUB_COMMAND_NAME_AUTO_REMOVE_LOGGING);

        containerBuilder.WithTextDisplay($"-# The system will attempt to remove any member with the specified roles according to the settings set using {manageCommandMention}.\n" +
            $"-# Extra logging is configurable using {loggingCommandMention}.");

        bool separatorAdded = false;

        await foreach (Role_AutoRemovalCondition condition in dbContext.Role_AutoRemovalConditions.Where(condition => condition.Guild.Id == guildId).AsAsyncEnumerable())
        {
            if (!separatorAdded)
            {
                separatorAdded = true;
                containerBuilder.WithSeparator()
                    .WithTextDisplay("### Role settings:");
            }

            containerBuilder.WithTextDisplay($"<@&{condition.TargetRoleId}>:\n- Removal type: `{condition.AutoRemoveType}`\n- Enabled: {condition.Enabled.ToEmote()}");
        }

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Flags = MessageFlags.ComponentsV2 | MessageFlags.Ephemeral;
            message.Components = builder.Build();
        });
    }
}
