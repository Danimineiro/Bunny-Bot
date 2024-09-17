using DataLayer.Model.GlobalData.GlobalUsers;
using Discord.WebSocket;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBot.SlashCommands.SubCommands.Settings;

internal class RemoveUserBirthday : ISubCommand
{
    public string CommandName { get; } = "remove_user";

    public string LogNameShort { get; } = "BD_Rm_User";

    public PostCommandAction PostCommandAction => throw new NotImplementedException();

    public ServicePresence AssociatedPresence => throw new NotImplementedException();

    public Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        throw new NotImplementedException();
    }
}
