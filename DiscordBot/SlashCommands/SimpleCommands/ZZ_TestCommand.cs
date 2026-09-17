using DataLayer;
using DataLayer.Components.Services.Commands;
using DataLayer.Model.Guilds.AutoRemove;
using DataLayer.Utils;
using Discord;
using Discord.Rest;
using Discord.WebSocket;
using Microsoft.Extensions.ObjectPool;
using System.Text;

namespace DiscordBot.SlashCommands.SimpleCommands;

public class ZZ_TestCommand(DiscordDbContext context, DiscordSocketClient client, ObjectPool<StringBuilder> stringBuilderPool) : IInjectableCommand<ZZ_TestCommand>
{
    public static string CommandName => "test_command";

    bool IInjectableCommand.IsGlobalCommand => false;

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync();

        ulong guildId = command.GetGuildId();

        AutoRemovalSettings settings = await context.GetOrCreateAutoRemovalSettings(guildId);
        SocketForumChannel channel = client.GetGuild(guildId).GetForumChannel(settings.AutoRemoveLoggingChannel);

        StringBuilder warningMessages = stringBuilderPool.Get();
        StringBuilder successMessages = stringBuilderPool.Get();

        try
        {
            await UserLogHelper.ScanForumChannelAndCreateGuildUserRestrictionLogEntries(client, channel, warningMessages, successMessages);
            await command.RespondWithError(warningMessages.ToString());

            RestInteractionMessage response = await command.GetOriginalResponseAsync();
            ComponentBuilderV2 components = InteractionHelper.CreateSuccessMessageComponentBuilder(successMessages.ToString());
            await response.ReplyAsync(components: components.Build());
        }
        finally
        {
            stringBuilderPool.Return(warningMessages);
            stringBuilderPool.Return(successMessages);
        }
    }
}
