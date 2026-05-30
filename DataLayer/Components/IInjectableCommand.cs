using Discord.WebSocket;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Text;

namespace DataLayer.Components;

public interface IInjectableCommand
{
    public Task Run(SocketSlashCommand command, Dictionary<string, object> parms);
}

public interface IInjectableCommand<TInjectable> : IInjectableCommand where TInjectable : IInjectableCommand<TInjectable>
{
    static abstract string CommandName { get; }
}
