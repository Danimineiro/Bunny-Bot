using DataLayer.Components;
using DataLayer.Model.GlobalData.GlobalEmotes;
using Discord;
using Discord.WebSocket;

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
        
        //using IDisposable? typingState = command.Channel?.EnterTypingState();

        try
        {
            await HandleCommand(command, parms);
        }
        catch (CommandHandlerException ex)
        {
            Emote sadEmote = ActiveData.RandomEmote(EmoteType.Sad);

            await RespondWithError(command, $"{ex.Message}\n-# Couldn't execute your command {sadEmote}");
            await Logger.Log($"An user error occured trying to handle a command of type {CommandName}", LogSeverity.Warning, ex, LogNameShort);
        }
        catch (Exception ex)
        {
            Emote sadEmote = ActiveData.RandomEmote(EmoteType.Sad);

            string message = ex.Message;
            if (message.Length != 0) message = $"\nThis is the error message we got:\n{message}";
            
            string errorResponse =
            $"""
                Sorry, something went wrong when trying to handle your command. {sadEmote} {message}
                Please ask a one of the bot creators to check the log at this timestamp: {DateTime.UtcNow}.
            """;

            await RespondWithError(command, errorResponse);
            await Logger.Log($"An error occured trying to handle a command of type {CommandName}", LogSeverity.Error, ex, LogNameShort);
        }
    }

    private static async Task RespondWithError(SocketSlashCommand command, string userMessage)
    {
        if (command.HasResponded)
        {
            await command.ModifyOriginalResponseAsync(response => response.Content = userMessage);
            return;
        }

        await command.RespondAsync(userMessage);
    }
}

public class CommandHandlerException(string message) : Exception(message);
