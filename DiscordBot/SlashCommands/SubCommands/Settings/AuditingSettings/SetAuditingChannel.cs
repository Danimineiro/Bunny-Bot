using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.AuditingSettings;

internal class SetAuditingChannel : ISubCommand
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IMessageLoggingService MessageLoggingService { get; } = Program.Services.GetRequiredService<IMessageLoggingService>();
    private IGuildSettingsService GuildSettingsService { get; } = Program.Services.GetRequiredService<IGuildSettingsService>();

    private DiscordSocketClient DiscordClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();

    public string CommandName { get; } = "set_auditing_channel";
    public string LogNameShort { get; } = "AS_Toggle";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.SaveServerData;
    public ServicePresence AssociatedPresence { get; } = ServicePresence.None;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        if (parms["channel"] is not IGuildChannel channel) throw new CommandHandlerException("The channel could not be parsed.");
        ulong guildId = command.GetGuildId();
        bool hadLoggingOn = false;
        await MessageLoggingService.ChangeAuditingSettings(guildId, settings =>
        {
            hadLoggingOn = settings.ShouldBeLogging;
            settings.ShouldBeLogging = true;
            settings.LoggingChannelID = channel.Id;
        });



        await command.ModifyOriginalResponseAsync(message => message.Content = $"Set logging channel to {channel.Name}.{(!hadLoggingOn ? " Automatically enabled logging." : "")}");
        await DiscordClientLogger.Log($"Auditing for {guildId} was enabled and the channel is {channel.Name}, ID: {channel.Id}.", source: LogNameShort);
        return;

    }
}
