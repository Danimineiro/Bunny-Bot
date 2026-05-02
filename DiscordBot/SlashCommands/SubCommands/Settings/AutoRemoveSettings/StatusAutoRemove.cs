using DataLayer;
using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.AutoRemoveSettings;

public class StatusAutoRemove : ISubCommand
{
    public string CommandName => "status";
    public string LogNameShort => "AutoRmStatus";

    public ServicePresence AssociatedPresence => ServicePresence.None;
    PostCommandAction ICommand.PostCommandAction => PostCommandAction.DoNothing;

    private const string COMMAND_NAME_SETTINGS = "settings";
    private const string SUB_COMMAND_NAME_AUTO_REMOVE_MANAGE = "auto_remove manage";
    private const string SUB_COMMAND_NAME_AUTO_REMOVE_LOGGING = "auto_remove logging";

    private static DiscordDbContext DbContext { get; } = Program.Services.GetRequiredService<DiscordDbContext>();
    private static IGuildSettingsService GuildSettings { get; } = Program.Services.GetRequiredService<IGuildSettingsService>();
    private static ICommandInformationService CommandService { get; } = Program.Services.GetRequiredService<ICommandInformationService>();
    private static DiscordSocketClient SocketClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();

        IGuildSettings guildSettings = await GuildSettings.GetReadonlyGuildSettingsAsync(guildId);

        bool canLogMessages = guildSettings.CanPostLogMessages(out _);
        bool isEnabled = await DbContext.AutoRemovalSettings.AnyAsync(settings => settings.Guild.Id == guildId && settings.AutoRemovalEnabled);

        AutoRemovalSettings settings = await DbContext.AutoRemovalSettings.FirstAsync(settings => settings.Guild.Id == guildId);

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
            
            -# {SocketClient.GetGuild(guildId).CurrentUser.GuildPermissions.KickMembers.ToEmote()} Has permission to kick members.
            -# {SocketClient.GetGuild(guildId).CurrentUser.GuildPermissions.BanMembers.ToEmote()} Has permission to ban members.
            """;

        ComponentBuilderV2 builder = CommandHelper.CreateSuccessMessageComponentBuilder("Auto removal system status", content);
        ContainerBuilder containerBuilder = (ContainerBuilder)builder.Components[0];

        SocketApplicationCommand settingsCommand = await CommandService.GetCommandWithName(COMMAND_NAME_SETTINGS);
        string manageCommandMention = settingsCommand.GetMention(SUB_COMMAND_NAME_AUTO_REMOVE_MANAGE);
        string loggingCommandMention = settingsCommand.GetMention(SUB_COMMAND_NAME_AUTO_REMOVE_LOGGING);

        containerBuilder.WithTextDisplay($"-# The system will attempt to remove any member with the specified roles according to the settings set using {manageCommandMention}.\n" +
            $"-# Extra logging is configurable using {loggingCommandMention}.");

        bool separatorAdded = false;

        await foreach (Role_AutoRemovalCondition condition in DbContext.Role_AutoRemovalConditions.Where(condition => condition.Guild.Id == guildId).AsAsyncEnumerable())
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
