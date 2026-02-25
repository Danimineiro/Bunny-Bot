using DataLayer.Model;
using Discord.WebSocket;
using System;

namespace DiscordBot.SlashCommands.SubCommands.Settings.AutoRemoveSettings;

public class EnableAutoRemove : ISubCommand
{
    public string CommandName => "enable";
    public string LogNameShort => "AutoRmOn";

    public ServicePresence AssociatedPresence => ServicePresence.None;

    PostCommandAction ICommand.PostCommandAction => PostCommandAction.DoNothing;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.RespondAsync("Enabled Autoremoval system.");
    }
}
