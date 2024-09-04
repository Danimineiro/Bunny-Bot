using DataLayer.Components;
using Discord;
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

        public async virtual Task ExecuteCommand(SocketSlashCommand command)
        {
            if (CommandName != command.CommandName) return;

            try
            {
                await HandleCommand(command);
            }
            catch (Exception ex)
            {
                await command.RespondAsync($"Sorry, something went wrong with your request. Please ask a moderator to check the log at this timestamp: {DateTime.UtcNow}");
                await Logger.Log("A user command failed.", LogSeverity.Error, ex, "CMDHandler");
            }
        }
    }

    public class CommandHandlerException(string message, Exception innerException) : Exception(message, innerException);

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
