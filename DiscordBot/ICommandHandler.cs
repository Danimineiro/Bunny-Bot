using Discord.WebSocket;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBot
{
    internal interface ICommandHandler
    {
        public string CommandName { get; }

        protected abstract Task HandleCommand(SocketSlashCommand command);

        public virtual Task LoadCommand(SocketSlashCommand command)
        {
            return HandleCommand(command);
        }
    }

    public static class Extensions
    {
        public static bool TryGetValue<T>(this IReadOnlyCollection<SocketSlashCommandDataOption> dic, int index, [NotNullWhen(true)] out T? value)
        {
            if (dic.ElementAt(index).Value is T obj)
            {
                value = obj;
                return true;
            }

            value = default;
            return false;
        }
    }
}
