using DataLayer;
using DataLayer.Components.Services;
using DataLayer.Components.Services.Commands;
using DataLayer.Components.Services.Guild.Management;
using DataLayer.Model.Guilds.AutoRemove;
using DataLayer.Utils;
using Discord;
using Discord.Rest;
using Discord.WebSocket;
using Microsoft.Extensions.ObjectPool;
using System.Text;

namespace DiscordBot.SlashCommands.SimpleCommands;

public class ZZ_TestCommand(DiscordDbContext context, DiscordSocketClient client, IDiscordClientLogger logger, ObjectPool<StringBuilder> stringBuilderPool, ICommandHandlingService commandHandler, IUserLogService userLogService) : IInjectableCommand<ZZ_TestCommand>
{
    public static string CommandName => "test_command";

    bool IInjectableCommand.IsGlobalCommand => false;

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync();

        ulong guildId = command.GetGuildId();

        AutoRemovalSettings settings = await context.GetOrCreateAutoRemovalSettings(guildId);
        SocketForumChannel channel = client.GetGuild(guildId).GetForumChannel(settings.AutoRemoveLoggingChannel);

        // Run contents on another thread
        await Task.Run(() => RunCore(command, channel)).ConfigureAwait(false);
    }

    public async void RunCore(SocketSlashCommand command, SocketForumChannel channel)
    {
        RestUserMessage? warningMessage = null;
        RestUserMessage? successMessage = null;
        RestUserMessage? infoMessage = null;

        try
        {
            ScanResults results = await userLogService.ScanForumChannelAndCreateGuildUserRestrictionLogEntries(channel);

            ComponentBuilderV2 warning = InteractionHelper.CreateWarningMessageComponentBuilder(string.Join('\n', results.WarningMessages));
            ComponentBuilderV2 success = InteractionHelper.CreateWarningMessageComponentBuilder(string.Join('\n', results.SuccessMessages));
            ComponentBuilderV2 info = InteractionHelper.CreateColoredMessageComponentBuilder(string.Join('\n', results.InfoMessages), Color.Blue);

            successMessage = await CreateAndConditionallySendMessage(command, results.SuccessMessages, Color.Green);
            successMessage = await CreateAndConditionallySendMessage(command, results.InfoMessages, Color.Blue);
            successMessage = await CreateAndConditionallySendMessage(command, results.WarningMessages, Color.Orange);

            if (results.ErrorMessages.Count == 0) return;

            await command.RespondWithError(string.Join('\n', results.ErrorMessages));
        }
        catch (Exception ex)
        {
            if (warningMessage is not null) await warningMessage.DeleteAsync();
            if (successMessage is not null) await successMessage.DeleteAsync();
            if (infoMessage is not null) await infoMessage.DeleteAsync();

            await commandHandler.HandleCommandError(command, CommandName, ex);
        }
    }

    private static async Task<RestUserMessage?> CreateAndConditionallySendMessage(SocketSlashCommand command, List<string> content, Color color)
    {
        if (content.Count == 0) return null;

        ComponentBuilderV2 builder = InteractionHelper.CreateColoredMessageComponentBuilder(string.Join('\n', content), color);
        RestUserMessage successMessage = await command.Channel.SendMessageAsync(components: builder.Build());

        await Task.Delay(100);
        return successMessage;
    }
}
