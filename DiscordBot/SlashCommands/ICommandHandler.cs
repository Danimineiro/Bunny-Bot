using DataLayer.Components;
using DataLayer.Model.GlobalData.GlobalEmotes;
using DataLayer.Model.GlobalData.GlobalUsers;
using Discord;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands;

internal interface ICommandHandler : ICommand
{
    public async virtual Task ExecuteCommand(SocketSlashCommand command)
    {
        if (CommandName != command.CommandName) return;
        Dictionary<string, object> parms = command.Data.Options.ToDictionary();

        using IDisposable? typingState = (command.Channel ?? await command.GetChannelAsync() as ISocketMessageChannel)?.EnterTypingState();

        try
        {
            await HandleCommand(command, parms);
            await SaveDataAndAddPresence(command, PostCommandAction, AssociatedPresence);
        }
        catch (SubCommandRouterException ex)
        {
            Emote sadEmote = ActiveData.RandomEmote(EmoteType.Sad);

            await RespondWithError(command, $"{ex.Message}\n-# Couldn't execute your command {sadEmote}");
            await Logger.Log($"An error occured trying to handle a command of type {CommandName}", LogSeverity.Critical, ex, LogNameShort);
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

    private static async Task SaveDataAndAddPresence(SocketSlashCommand command, PostCommandAction postCommandAction, ServicePresence associatedPresence)
    {
        ActiveData.GlobalData.UserDatas.UpdateUserLastSeen(command.User.Id);
        if (postCommandAction == PostCommandAction.DoNothing) return;
        if (command.GuildId == null) throw new NullReferenceException("Was tasked to save data, but guildID was null");

        if ((postCommandAction & ~PostCommandAction.SaveServerData) != 0)
        {
            await ActiveData.SaveServerData(command.GuildId.Value);
        }

        if ((postCommandAction & ~PostCommandAction.AddServicePresence) != PostCommandAction.SaveGlobalData)
        {
            ActiveData.AddServicePresenceToUser(command.User.Id, command.GuildId.Value, associatedPresence);
        }

        if ((postCommandAction & ~PostCommandAction.TryRemoveServicePresence) != PostCommandAction.SaveGlobalData)
        {
            //TODO: Check if you can remove the service presence
            //ActiveData.AddServicePresenceToUser(command.User.Id, command.GuildId.Value, associatedPresence);
            await Logger.Log("Method not implemented", LogSeverity.Warning, new NotImplementedException(), "RmService");
        }

        if ((postCommandAction & ~PostCommandAction.SaveGlobalData) != 0)
        {
            await ActiveData.SaveGlobalData();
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

public class SubCommandRouterException(string expectedSubCommandName) : Exception($"A subcommand with the name: {expectedSubCommandName} was missing.");

public class CommandHandlerException(string message) : Exception(message);
