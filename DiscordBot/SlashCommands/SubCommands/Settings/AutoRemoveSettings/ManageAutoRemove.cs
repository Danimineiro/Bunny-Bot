using DataLayer.Model;
using Discord.WebSocket;
using System;

namespace DiscordBot.SlashCommands.SubCommands.Settings.AutoRemoveSettings;

public class ManageAutoRemove : ISubCommand
{
    public string CommandName => "manage";
    public string LogNameShort => "AutoRmManage";

    public ServicePresence AssociatedPresence => ServicePresence.None;
    PostCommandAction ICommand.PostCommandAction => PostCommandAction.DoNothing;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.RespondAsync("Managing Autoremoval system.");
    }
}
