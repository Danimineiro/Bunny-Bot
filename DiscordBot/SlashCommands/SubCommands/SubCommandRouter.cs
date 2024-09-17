using DataLayer.Model.GlobalData.GlobalUsers;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands;

internal abstract class SubCommandRouter : ICommand
{
    protected abstract string CommandName { get; }

    public abstract string LogNameShort { get; }

    public virtual bool IsSubCommandGroup => this as ISubCommand != null;

    string ICommand.CommandName => CommandName;

    protected abstract ISubCommand[] SubCommands { get; }

    private Dictionary<string, ISubCommand> SubCommandsMap { get; } = [];

    public PostCommandAction PostCommandAction { get; private set; } = PostCommandAction.DoNothing;

    public ServicePresence AssociatedPresence { get; private set; } = ServicePresence.None;

    public SubCommandRouter()
    {
        foreach (ISubCommand subCommandHandler in SubCommands)
        {
            SubCommandsMap[subCommandHandler.CommandName] = subCommandHandler;
        }
    }

    async Task ICommand.HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        string subCommand = parms.Keys.First();

        Dictionary<string, object> subCommandparms;
        if (IsSubCommandGroup)
        {
            subCommandparms = command.Data.Options.First().Options.First().Options.ToDictionary();
        }
        else
        {
           subCommandparms = command.Data.Options.First().Options.ToDictionary();
        }

        if (!SubCommandsMap.TryGetValue(subCommand, out ISubCommand? handler)) throw new SubCommandRouterException(subCommand);

        await handler.HandleCommand(command, subCommandparms);

        (PostCommandAction, AssociatedPresence) = (handler.PostCommandAction, handler.AssociatedPresence);
    }
}
