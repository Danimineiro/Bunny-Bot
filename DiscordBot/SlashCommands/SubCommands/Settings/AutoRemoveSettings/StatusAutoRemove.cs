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

    private static DiscordDbContext DbContext { get; } = Program.Services.GetRequiredService<DiscordDbContext>();
    private static IGuildSettingsService GuildSettings { get; } = Program.Services.GetRequiredService<IGuildSettingsService>();
    private static IReactionEmoteService ReactionEmoteService { get; } = Program.Services.GetRequiredService<IReactionEmoteService>();
    private static ICommandInformationService CommandService { get; } = Program.Services.GetRequiredService<ICommandInformationService>();

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();

        IGuildSettings guildSettings = await GuildSettings.GetReadonlyGuildSettingsAsync(guildId);

        bool canLogMessages = guildSettings.CanPostLogMessages(out _);
        bool isEnabled = await DbContext.AutoRemovalSettings.AnyAsync(settings => settings.Guild.Id == guildId && settings.AutoRemovalEnabled);

        Emote hypeEmote = ReactionEmoteService.RandomEmote(guildId, EmoteType.Hype);
        string enabledDisabled = isEnabled ? "enabled" : "disabled";

        SocketApplicationCommand manageCommand = await CommandService.GetCommandWithName(COMMAND_NAME_SETTINGS);
        string manageCommandMention = manageCommand.GetMention(SUB_COMMAND_NAME_AUTO_REMOVE_MANAGE);

        string content =
            $"""
            {canLogMessages.ToEmote()} Logging enabled.
            {isEnabled.ToEmote()} Auto removal system {enabledDisabled}.
            """;

        ComponentBuilderV2 builder = CommandHelper.CreateSuccessMessageComponentBuilder("Auto removal system status", content, hypeEmote);
        ContainerBuilder containerBuilder = (ContainerBuilder)builder.Components[0];

        containerBuilder.WithTextDisplay($"-# The system will attempt to remove any member with the specified roles according to the settings set using {manageCommandMention}.");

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
