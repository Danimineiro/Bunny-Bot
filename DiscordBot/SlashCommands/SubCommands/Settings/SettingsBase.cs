using DataLayer.Model.GlobalData.GlobalUsers;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.Settings;

internal abstract class SettingsBase : ISubCommand
{
    public abstract string CommandName { get; }

    public virtual string LogNameShort { get; } = "Settings";

    public virtual PostCommandAction PostCommandAction { get; } = PostCommandAction.SaveServerData;

    public virtual ServicePresence AssociatedPresence { get; } = ServicePresence.None;

    public abstract Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms);
}
