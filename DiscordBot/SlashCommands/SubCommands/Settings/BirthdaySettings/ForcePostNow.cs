using DataLayer.Components.Services;
using DataLayer.Components.Services.Commands;
using DataLayer.Utils;
using Discord.WebSocket;
using DiscordBot.TimedActions;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal sealed class ForcePostNow(IDiscordClientLogger logger) : IInjectableCommand<ForcePostNow>
{
    private const string LogNameShort = "Settings";
    public static string CommandName => "settings birthdays force_post_now";

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.RespondAsync("Attempting to post birthday messages...");
        await logger.Log("A user is attempting to force post birthday messages", source: LogNameShort);

        string result = await BirthdayTasks.ForcePostForServer(command.GetGuildId()) ?? "Somehow we don't know what happened... Did it work??";
        await command.ModifyOriginalResponseAsync(message => message.Content = result);

        await logger.Log($"Force posted birthday messages for a server with result: {result}", source: LogNameShort);
    }
}
