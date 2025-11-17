using DataLayer;
using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands;

internal interface ICommandHandler : ICommand
{
    private static IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private static IGlobalUserService UserService { get; } = Program.Services.GetRequiredService<IGlobalUserService>();
    private static IReactionEmoteService ReactionEmoteService { get; } = Program.Services.GetRequiredService<IReactionEmoteService>();

    public async virtual Task ExecuteCommand(SocketSlashCommand command)
    {
        if (command.HasResponded) return;
        if (CommandName != command.CommandName) return;

        if (!await DiscordDbContext.DbContextSemaphore.WaitAsync(1000))
        {
            await command.RespondAsync("It appears that the bot is currently unusually busy and could not process your request within an acceptable timeframe. Please try again.", ephemeral: true);
            return;
        }

        try
        {
            Dictionary<string, object> parms = command.Data.Options.ToDictionary();

            using IDisposable? typingState = (command.Channel ?? await command.GetChannelAsync() as ISocketMessageChannel)?.EnterTypingState();

            try
            {
                await HandleCommand(command, parms);
                await SaveDataAndAddPresence(command, PostCommandAction, AssociatedPresence);
            }
            catch (SubCommandRouterException ex)
            {
                await DiscordClientLogger.Log($"An error occured trying to handle a command of type {CommandName}", LogSeverity.Critical, ex, LogNameShort);

                Emote sadEmote = TryGetSadEmote(command);
                await RespondWithError(command, $"-# Couldn't execute your command due to a routing error. {sadEmote}");
            }
            catch (CommandHandlerException ex)
            {
                await DiscordClientLogger.Log($"An user error occured trying to handle a command of type {CommandName}", LogSeverity.Warning, ex, LogNameShort);

                Emote sadEmote = TryGetSadEmote(command);
                await RespondWithError(command, $"{ex.Message}\n-# Couldn't execute your command {sadEmote}");
            }
            catch (Exception ex)
            {
                await DiscordClientLogger.Log($"An error occured trying to handle a command of type {CommandName}", LogSeverity.Error, ex, LogNameShort);

                Emote sadEmote = TryGetSadEmote(command);

                string message = ex.Message;
                if (message.Length != 0) message = $"\nThis is the error message we got:\n{message}";

                string errorResponse =
                $"""
                    Sorry, something went wrong when trying to handle your command. {sadEmote} {message}
                    Please ask a one of the bot creators to check the log at this timestamp: {DateTime.UtcNow}. 
                """;

                await RespondWithError(command, errorResponse);
            }
        }
        finally
        {
            DiscordDbContext.DbContextSemaphore.Release();
        }
    }

    private static Emote TryGetSadEmote(SocketSlashCommand command)
    {
        try
        {
            return ReactionEmoteService.RandomEmote(command.GetGuildId(), EmoteType.Sad);
        }
        catch
        {
            return Emote.Parse(@"<:BlankFallback:1284097310397304875>");
        }
    }

    private static async Task SaveDataAndAddPresence(SocketSlashCommand command, PostCommandAction postCommandAction, ServicePresence associatedPresence)
    {
        await UserService.UpdateUserLastSeen(command.User.Id);
        if (postCommandAction == PostCommandAction.DoNothing) return;
        if (command.GuildId == null) throw new NullReferenceException("Was tasked to save data, but guildID was null");

        if (postCommandAction.HasFlag(PostCommandAction.AddServicePresence))
        {
            await UserService.AddServicePresence(command.User.Id, command.GuildId.Value, associatedPresence);
        }

        if (postCommandAction.HasFlag(PostCommandAction.TryRemoveServicePresence))
        {
            await UserService.RemoveServicePresence(command.User.Id, command.GuildId.Value, associatedPresence);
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
