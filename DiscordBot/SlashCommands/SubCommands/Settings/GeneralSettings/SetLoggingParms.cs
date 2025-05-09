using DataLayer.Components;
using DataLayer.Model;
using DataLayer.Model.ServiceModules.Emotes;
using DataLayer.Model.ServiceModules.Settings;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.GeneralSettings;

internal sealed class SetLoggingParms : SettingsBase
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IGuildDataService ServerDataService { get; } = Program.Services.GetRequiredService<IGuildDataService>();
    private IReactionEmoteService ReactionEmoteService { get; } = Program.Services.GetRequiredService<IReactionEmoteService>();

    public override string CommandName { get; } = "set_logging_parms";

    public override async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        if (parms["channel"] is not IGuildChannel channel) throw new CommandHandlerException("The channel could not be parsed.");
        if (parms["interval_hours"] is not long hours) throw new CommandHandlerException("The amount of hours could not be parsed.");

        ulong guildId = command.GetGuildId();
        
        GuildData serverData = ServerDataService.GetGuildData(guildId);
        SettingsModule settingsModule = serverData.SettingsModule;
        settingsModule.LoggingEnabled = true;
        settingsModule.LoggingIntervalHours = Convert.ToInt32(hours);
        settingsModule.LoggingChannelID = channel.Id;

        await command.ModifyOriginalResponseAsync(message => message.Content = $"Logging was enabled successfully!{ReactionEmoteService.RandomEmote(guildId, EmoteType.Hype)}\nWe will post in {channel.Name} every {hours} hours.");
        await DiscordClientLogger.Log($"Enabled logging for guild with ID: {guildId} in channel {channel.Name}({channel.Id}) with interval of {hours}h.");
    }
}
