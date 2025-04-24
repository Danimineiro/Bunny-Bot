using DataLayer.Components;
using Discord.WebSocket;
using DiscordBot.TimedActions;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal sealed class ForcePostNow : SettingsBase
{
    private static IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    public override string CommandName { get; } = "force_post_now";

    public override PostCommandAction PostCommandAction { get; } = PostCommandAction.DoNothing;

    public override async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.RespondAsync("Attempting to post birthday messages...");
        await DiscordClientLogger.Log("A user is attempting to force post birthday messages", source: LogNameShort);

        string result = await BirthdayTasks.ForcePostForServer(command.GetGuildID()) ?? "Somehow we don't know what happened... Did it work??";
        await command.ModifyOriginalResponseAsync(message => message.Content = result);

        await DiscordClientLogger.Log($"Force posted birthday messages for a server with result: {result}", source: LogNameShort);
    }
}
