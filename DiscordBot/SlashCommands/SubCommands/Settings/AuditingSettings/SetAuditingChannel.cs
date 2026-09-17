using DataLayer.Components.Services;
using DataLayer.Components.Services.Commands;
using DataLayer.Components.Services.Guild;
using DataLayer.Utils;
using Discord;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.Settings.AuditingSettings;

internal class SetAuditingChannel(IDiscordClientLogger logger, IMessageLoggingService messageLogger) : IInjectableCommand<SetAuditingChannel, IGuildChannel>
{
    private const string LogNameShort = "AS_Toggle";
    public static string CommandName => "settings auditing set_auditing_channel";

    async Task IInjectableCommand<SetAuditingChannel, IGuildChannel>.Run(SocketSlashCommand command, IGuildChannel channel)
    {
        await command.DeferAsync(true);

        ulong guildId = command.GetGuildId();
        bool hadLoggingOn = false;
        await messageLogger.ChangeAuditingSettings(guildId, settings =>
        {
            hadLoggingOn = settings.ShouldBeLogging;
            settings.ShouldBeLogging = true;
            settings.LoggingChannelID = channel.Id;
        });

        await command.ModifyOriginalResponseAsync(message => message.Content = $"Set logging channel to {channel.Name}.{(!hadLoggingOn ? " Automatically enabled logging." : "")}");
        await logger.Log($"Auditing for {guildId} was enabled and the channel is {channel.Name}, ID: {channel.Id}.", source: LogNameShort);
        return;
    }

    IGuildChannel IInjectableCommand<SetAuditingChannel, IGuildChannel>.ValidateAndUnbox(Dictionary<string, object> parms)
    {
        if (parms["channel"] is not IGuildChannel channel) throw new CommandHandlerException("The channel could not be parsed.");
        if (channel.ChannelType is not ChannelType.Text) throw new UserErrorException("The channel selected for this type of logging is required to be a text channel.", "Please submit a text channel.");

        return channel;
    }
}
