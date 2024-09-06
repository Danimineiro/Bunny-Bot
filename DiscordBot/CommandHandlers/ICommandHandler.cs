using DataLayer.Components;
using Discord;
using Discord.WebSocket;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBot.CommandHandlers
{
    internal interface ICommandHandler
    {
        public string CommandName { get; }

        protected abstract Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms);

        public async virtual Task ExecuteCommand(SocketSlashCommand command)
        {
            if (CommandName != command.CommandName) return;
            Dictionary<string, object> parms = command.Data.Options.ToDictionary(option => option.Name, option => option.Value);

            try
            {
                await HandleCommand(command, parms);
            }
            catch (Exception ex)
            {
                await command.RespondAsync($"Sorry, something went wrong with your request. Please ask a moderator to check the log at this timestamp: {DateTime.UtcNow}");

                string message = ex.Message;
                if (message.Length == 0)
                {
                    message = $"An error occured trying to handle a command of type {CommandName}";
                }

                await Logger.Log(ex.Message, LogSeverity.Error, ex, "CMDHandler");
            }
        }
    }

    public class CommandHandlerException(string message, Exception innerException) : Exception(message, innerException);
}
