using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.ObjectPool;
using System.Text;

namespace DataLayer.Components;

public class CommandHandlingService : ICommandHandlingService, IServiceInitializable
{
    private DiscordSocketClient SocketClient { get; }
    private ObjectPool<StringBuilder> StringBuilderPool { get; }
    private IDiscordClientLogger Logger { get; }
    private IServiceProvider Provider { get; }
    private IReactionEmoteService Reactions { get; }

    private const string LogNameShort = "CMD_Handler";

    public CommandHandlingService(IServiceProvider provider, DiscordSocketClient client, ObjectPool<StringBuilder> stringBuilderPool, IDiscordClientLogger logger, IReactionEmoteService reactions)
    {
        Provider = provider;
        SocketClient = client; 
        StringBuilderPool = stringBuilderPool;
        Logger = logger;
        Reactions = reactions;

        SocketClient.SlashCommandExecuted += SocketClient_SlashCommandExecuted;
    }

    private async Task SocketClient_SlashCommandExecuted(SocketSlashCommand command)
    {
        string commandName = GetCommandNameAndParms(command, out Dictionary<string, object> parms);

        if (Provider.GetKeyedService<IInjectableCommand>(commandName) is not IInjectableCommand commandHandler) return;

        try
        {
            await commandHandler.Run(command, parms).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await Logger.Log($"An error occured trying to handle a command of type {commandName}", LogSeverity.Error, ex, LogNameShort);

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
        finally
        {
            if (commandHandler is IDisposable disposable) disposable.Dispose();
        }
    }

    private string GetCommandNameAndParms(SocketSlashCommand args, out Dictionary<string, object> parms)
    {
        StringBuilder commandNameBuilder = StringBuilderPool.Get();

        try
        {
            SocketSlashCommandData data = args.Data;
            parms = [];

            commandNameBuilder.Append(data.Name);

            if (data.Options.FirstOrDefault() 
                is not (SocketSlashCommandDataOption options 
                and { Type: ApplicationCommandOptionType.SubCommandGroup or ApplicationCommandOptionType.SubCommand }))
            {
                parms = data.Options.ToDictionary();
                return commandNameBuilder.ToString();
            }

            HandleOptions(ref options, commandNameBuilder);
            parms = options.Options.ToDictionary();

            return commandNameBuilder.ToString();
        }
        finally
        {
            StringBuilderPool.Return(commandNameBuilder);
        }
    }

    private static void HandleOptions(ref SocketSlashCommandDataOption options, StringBuilder commandNameBuilder)
    {        
        commandNameBuilder.Append(' ').Append(options.Name);

        if (options.Type is not ApplicationCommandOptionType.SubCommandGroup) return;

        // SubCommandGroup have deeper options
        options = options.Options.First();
        commandNameBuilder.Append(' ').Append(options.Name);        
    }

    void IServiceInitializable.InitService()
    {
        SocketClient.Ready += SocketClient_Ready;
    }

    private async Task SocketClient_Ready()
    {

    }

    private Emote TryGetSadEmote(SocketSlashCommand command)
    {
        try
        {
            if (command.GuildId is not ulong guildId) return Emote.Parse(@"<:BlankFallback:1284097310397304875>");

            return Reactions.RandomEmote(guildId, EmoteType.Sad);
        }
        catch
        {
            return Emote.Parse(@"<:BlankFallback:1284097310397304875>");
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
