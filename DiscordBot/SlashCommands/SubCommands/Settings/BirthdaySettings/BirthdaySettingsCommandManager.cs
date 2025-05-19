using Discord.WebSocket;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;
internal class BirthdaySettingsCommandManager : SettingsBase
{
    public override string CommandName { get; } = "";

    public override Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        throw new NotImplementedException();
    }
}
