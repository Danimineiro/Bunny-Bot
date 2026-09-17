using DataLayer.Components.Services;
using DataLayer.Components.Services.Commands;
using DataLayer.Components.Services.Guild;
using DataLayer.Utils;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SimpleCommands;

internal class InitializeServer(IDiscordClientLogger logger, IDBDiscordGuildService guildService) : IInjectableCommand<InitializeServer>
{
    private const string LogNameShort = "InitDB";
    public static string CommandName { get; } = "init_server";

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        await logger.Log("Attempting to initialize the ServerData for a Guild", source: LogNameShort);

        ulong guildId = command.GetGuildId();

        if (!await guildService.TryInitializeGuild(guildId))
        {
            await command.ModifyOriginalResponseAsync(message => message.Content = "Your server is already registered with the bot");
            await logger.LogInformation("Initialize failed: already initialized.", LogNameShort);
            return;
        }

        await command.ModifyOriginalResponseAsync(message => message.Content += "\n Successfully initialized the database for your server!");
        await logger.LogInformation($"Initialize successs", LogNameShort);
    }
}
