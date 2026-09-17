using Discord.WebSocket;

namespace DataLayer.Components.Services.Commands;

public interface IInjectableCommand
{
    public Task Run(SocketSlashCommand command, Dictionary<string, object> parms);

    public virtual bool IsGlobalCommand => true;
    public virtual string InternalCommandName => throw new NotImplementedException();
}

public interface IInjectableCommand<TInjectable> : IInjectableCommand where TInjectable : IInjectableCommand<TInjectable>
{
    static abstract string CommandName { get; }

    string IInjectableCommand.InternalCommandName => TInjectable.CommandName;
}

public interface IInjectableCommand<TInjectable, TParms> : IInjectableCommand<TInjectable> where TInjectable : IInjectableCommand<TInjectable>
{
    Task IInjectableCommand.Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        TParms unboxedParms = ValidateAndUnbox(parms);

        return Run(command, unboxedParms);
    }

    protected Task Run(SocketSlashCommand command, TParms parms);

    protected TParms ValidateAndUnbox(Dictionary<string, object> parms);
}
