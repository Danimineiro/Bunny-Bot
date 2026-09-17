using DataLayer.Components.Services;
using DataLayer.Components.Services.Commands;
using DataLayer.Components.Services.Guild;
using DataLayer.Model.Guilds.Emotes;
using DataLayer.Utils;
using Discord;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.Settings.GeneralSettings;

internal sealed class SetLoggingParms(IDiscordClientLogger logger, IGuildSettingsService settings, IReactionEmoteService emotes) : IInjectableCommand<SetLoggingParms, SetLoggingParms.Parms>
{
    public static string CommandName => "settings general set_logging_parms";

    async Task IInjectableCommand<SetLoggingParms, Parms>.Run(SocketSlashCommand command, Parms parms)
    {
        await command.DeferAsync(true);

        ulong guildId = command.GetGuildId();
        (IGuildChannel channel, long hours) = parms;

        await settings.ChangeSettings(guildId, settings =>
        {
            settings.LoggingEnabled = true;
            settings.LoggingIntervalHours = Convert.ToInt32(hours);
            settings.LoggingChannelId = channel.Id;
        });

        await command.ModifyOriginalResponseAsync(message => message.Content = $"Logging was enabled successfully!{emotes.RandomEmote(guildId, EmoteType.Hype)}\nWe will post in {channel.Name} every {hours} hours.");
        await logger.Log($"Enabled logging for guild with ID: {guildId} in channel {channel.Name}({channel.Id}) with interval of {hours}h.");
    }

    Parms IInjectableCommand<SetLoggingParms, Parms>.ValidateAndUnbox(Dictionary<string, object> parms)
    {
        if (parms["channel"] is not IGuildChannel channel) throw new CommandHandlerException("The channel could not be parsed.");
        if (parms["interval_hours"] is not long hours) throw new CommandHandlerException("The amount of hours could not be parsed.");
        if (channel.ChannelType is not ChannelType.Text) throw new UserErrorException("The channel selected for this type of logging is required to be a text channel.", "Please submit a text channel.");

        return new Parms
        {
            Channel = channel,
            Hours = hours
        };
    }

    private record Parms
    {
        public required IGuildChannel Channel { get; init; }
        public required long Hours { get; init; }

        public void Deconstruct(out IGuildChannel channel, out long hours) =>
            (channel, hours) = (Channel, Hours);
    }
}
