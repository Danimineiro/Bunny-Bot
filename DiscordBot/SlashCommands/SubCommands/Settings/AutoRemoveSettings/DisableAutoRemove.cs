using DataLayer.Model;
using Discord.WebSocket;
using System;

namespace DiscordBot.SlashCommands.SubCommands.Settings.AutoRemoveSettings;

public class DisableAutoRemove : ISubCommand
{
    public string CommandName => "disable";
    public string LogNameShort => "AutoRmDisable";

    public ServicePresence AssociatedPresence => ServicePresence.None;
    PostCommandAction ICommand.PostCommandAction => PostCommandAction.DoNothing;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.RespondAsync("Disabled Autoremoval system.");
    }
}
