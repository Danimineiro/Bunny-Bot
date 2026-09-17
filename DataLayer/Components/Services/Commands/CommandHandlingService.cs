using DataLayer.Components.Services.Guild;
using DataLayer.Model.Guilds.Emotes;
using DataLayer.Utils;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.ObjectPool;
using System.Text;

namespace DataLayer.Components.Services.Commands;

public class CommandHandlingService : ICommandHandlingService, IServiceInitializable
{
    private DiscordSocketClient SocketClient { get; }
    private ObjectPool<StringBuilder> StringBuilderPool { get; }
    private IDiscordClientLogger Logger { get; }
    private IServiceProvider Provider { get; }
    private IReactionEmoteService Reactions { get; }
    private ICommandInformationService Commands { get; }

    private const string LogNameShort = "CMD_Handler";

    public CommandHandlingService(IServiceProvider provider, DiscordSocketClient client, ObjectPool<StringBuilder> stringBuilderPool, IDiscordClientLogger logger, IReactionEmoteService reactions, ICommandInformationService commands)
    {
        Provider = provider;
        SocketClient = client;
        StringBuilderPool = stringBuilderPool;
        Logger = logger;
        Reactions = reactions;
        Commands = commands;

        SocketClient.SlashCommandExecuted += SocketClient_SlashCommandExecuted;
    }

    private async Task SocketClient_SlashCommandExecuted(SocketSlashCommand command)
    {
        string commandName = GetCommandNameAndParms(command, out Dictionary<string, object> parms);

        IInjectableCommand? commandHandler = null;

        try
        {
            commandHandler = Provider.GetRequiredKeyedService<IInjectableCommand>(commandName);
        }
        catch (Exception ex)
        {
            await Logger.Log($"An error occured trying to handle a command of type {commandName}", LogSeverity.Error, ex, LogNameShort);

            Emote sadEmote = TryGetSadEmote(command);
            string errorResponse =
            $"""
            Sorry, something went wrong when trying to handle your command. {sadEmote}
            The command you were trying to execute, does not seem to have a registered handler.
            Please ask a one of the bot creators to check the log at this timestamp: {DateTime.UtcNow}. 
            """;

            await RespondWithError(command, errorResponse);
            return;
        }

        try
        {
            await commandHandler.Run(command, parms).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await HandleCommandError(command, commandName, ex);
        }
        finally
        {
            if (commandHandler is IDisposable disposable) disposable.Dispose();
        }
    }

    public async Task HandleCommandError(SocketSlashCommand command, string commandName, Exception exception) => await (exception switch
    {
        UserErrorException ex => HandleUserError(command, ex),
        _ => HandleCommandErrorCore(command, commandName, exception)
    });

    private async Task HandleUserError(SocketSlashCommand command, UserErrorException ex)
    {
        Emote sadEmote = TryGetSadEmote(command);
        ComponentBuilderV2 builder = ex.Remedy switch
        {
            string remedy => InteractionHelper.CreateFailureMessageComponentBuilder(ex.Message, remedy, sadEmote),
            _ => InteractionHelper.CreateFailureMessageComponentBuilder(ex.Message, sadEmote)
        };

        await command.OverwriteOrSendResponse(builder);
    }

    private async Task HandleCommandErrorCore(SocketSlashCommand command, string commandName, Exception ex)
    {
        await Logger.Log($"An error occured trying to handle a command of type {commandName}", LogSeverity.Error, ex, LogNameShort);

        Emote sadEmote = TryGetSadEmote(command);

        string errorResponse = $"Sorry, something went wrong when trying to handle your command. {sadEmote}";

        ComponentBuilderV2 builder = InteractionHelper.CreateFailureMessageComponentBuilder("An error occured.", errorResponse, sadEmote);
        ContainerBuilder containerBuilder = (ContainerBuilder)builder.Components[0];

        string message = ex.Message;
        if (message.Length > 0)
        {
            message = $">>> ```\n> {message.ReplaceLineEndings($"{Environment.NewLine}> ")}```";
            containerBuilder.WithSeparator().WithTextDisplay(message);
        }

        containerBuilder.WithSeparator().WithTextDisplay($"-# Please ask a one of the bot creators to check the log at this timestamp: {DateTime.UtcNow.ToDiscordString()}.");

        await RespondWithError(command, errorResponse);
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
        SocketClient.Ready += CommandHealthCheck;
    }

    private async Task CommandHealthCheck()
    {
        const string LogNameShort = "HealthCheck";

        await Logger.LogInformation("Commencing Command health check", LogNameShort);

        List<string> commandsList = await GetCommandsList();
        await Logger.LogInformation($"Checking existence of {commandsList.Count} commands.", LogNameShort);

        List<string> handlerNames = [.. Provider.GetServices<IInjectableCommand>()
            .Where(handler => handler.IsGlobalCommand)
            .Select(handler => handler.InternalCommandName)];

        await Logger.LogInformation($"{handlerNames.Count} handlers are registered.", LogNameShort);

        List<string> commandDifferences = [.. commandsList.Except(handlerNames)];
        List<string> handlerDifferences = [.. handlerNames.Except(commandsList)];

        if (commandDifferences.Count > 0) await Logger.LogWarning($"Commands as registered to discord contain {commandDifferences.Count} difference(s) to command handlers loaded.", LogNameShort);

        foreach (string difference in commandDifferences)
        {
            await Logger.LogWarning($"Difference: '{difference}'", LogNameShort);
        }

        if (handlerDifferences.Count > 0) await Logger.LogWarning($"Command handlers loaded contain {handlerDifferences.Count} difference(s) to Commands as registered to discord.", LogNameShort);

        foreach (string difference in handlerDifferences)
        {
            await Logger.LogWarning($"Difference: '{difference}'", LogNameShort);
        }

        await Logger.LogInformation($"Command health check completed. {commandDifferences.Count + handlerDifferences.Count} differences total.", LogNameShort);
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
        ComponentBuilderV2 builder = InteractionHelper.CreateFailureMessageComponentBuilder(userMessage);
        await command.OverwriteOrSendResponse(builder);
    }

    private async Task<List<string>> GetCommandsList()
    {
        IReadOnlyCollection<SocketApplicationCommand> commands = await Commands.GetCommands().ConfigureAwait(false);
        List<string> commandsList = [];

        foreach (SocketApplicationCommand command in commands)
        {
            bool posted = false;

            foreach (SocketApplicationCommandOption subCommand in command.Options.Where(item => item is SocketApplicationCommandOption option and { Type: ApplicationCommandOptionType.SubCommand or ApplicationCommandOptionType.SubCommandGroup }))
            {
                posted = false;

                foreach (SocketApplicationCommandOption innerSubCommand in subCommand.Options.Where(item => item is SocketApplicationCommandOption option and { Type: ApplicationCommandOptionType.SubCommand }))
                {
                    commandsList.Add($"{command.Name} {subCommand.Name} {innerSubCommand.Name}");
                    posted = true;
                }

                if (posted) continue;

                commandsList.Add($"{command.Name} {subCommand.Name}");
                posted = true;
            }

            if (posted) continue;

            commandsList.Add(command.Name);
        }

        return commandsList;
    }
}
