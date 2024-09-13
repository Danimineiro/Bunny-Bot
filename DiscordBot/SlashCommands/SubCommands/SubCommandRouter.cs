using DataLayer.Model.GlobalData.GlobalUsers;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands;

internal abstract class SubCommandRouter : ICommandHandler
{
    protected abstract string TopLevelCommandName { get; }

    public abstract string LogNameShort { get; }

    string ICommand.CommandName => TopLevelCommandName;

    protected abstract ISubCommandHandler[] SubCommands { get; }

    private Dictionary<string, ISubCommandHandler> SubCommandsMap { get; } = [];

    public PostCommandAction PostCommandAction { get; private set; } = PostCommandAction.DoNothing;

    public ServicePresence AssociatedPresence { get; private set; } = ServicePresence.None;

    public SubCommandRouter()
    {
        foreach (ISubCommandHandler subCommandHandler in SubCommands)
        {
            SubCommandsMap[subCommandHandler.CommandName] = subCommandHandler;
        }
    }

    async Task ICommand.HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        string subCommand = parms.Keys.First();
        Dictionary<string, object> subCommandparms = command.Data.Options.First().Options.ToDictionary();

        if (!SubCommandsMap.TryGetValue(subCommand, out ISubCommandHandler? handler)) throw new SubCommandRouterException(subCommand);

        await handler.HandleCommand(command, subCommandparms);
        (PostCommandAction, AssociatedPresence) = (handler.PostCommandAction, handler.AssociatedPresence);
    }
}
