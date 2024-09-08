using DataLayer.Components;
using DataLayer.Model.GlobalData.GlobalEmotes;
using Discord;
using Discord.WebSocket;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBot.CommandHandlers;

internal interface ICommandHandler
{
    public string CommandName { get; }

    public string LogNameShort { get; }

    public virtual async ValueTask LogMessage(string message, LogSeverity severity = LogSeverity.Info, Exception? ex = null)
    {
        await Logger.Log(message, severity, ex, LogNameShort);
    }

    protected Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms);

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
            string userMessage = $"Sorry, something went wrong with your request: {ex.Message} \nPlease ask a moderator to check the log at this timestamp: {DateTime.UtcNow}";
            if (command.HasResponded)
            {
                await command.ModifyOriginalResponseAsync(response => response.Content = userMessage);
            }
            else
            {
                await command.RespondAsync(userMessage);
            }

            string message = ex.Message;
            if (message.Length == 0)
            {
                Emote sadEmote = ActiveDatas.RandomEmote(EmoteType.Sad);
                message = $"An error occured trying to handle a command of type {CommandName}. {sadEmote}";
            }

            await Logger.Log($"An error occured trying to handle a command of type {CommandName}", LogSeverity.Error, ex, "CMDHandler");
        }
    }
}

public class CommandHandlerException(string message) : Exception(message);
