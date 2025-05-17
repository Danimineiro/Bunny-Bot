using DataLayer.Components;
using DataLayer.Model;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SimpleCommands;

internal class InitializeServer : ICommandHandler
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IGuildDataService ServerDataService { get; } = Program.Services.GetRequiredService<IGuildDataService>();
    private IDBDiscordGuildService DBDiscordGuildService { get; } = Program.Services.GetRequiredService<IDBDiscordGuildService>();

    public string CommandName { get; } = "init_server";

    public string LogNameShort { get; } = "InitDB";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.SaveServerData;

    public ServicePresence AssociatedPresence { get; } = ServicePresence.None;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        await DiscordClientLogger.Log("Attempting to initialize the ServerData for a Guild", source: LogNameShort);

        ulong guildId = command.GetGuildId();

        if (!await DBDiscordGuildService.TryInitializeGuild(guildId))
        {
            await command.ModifyOriginalResponseAsync(message => message.Content = "Your server is already registered with the bot");
            await DiscordClientLogger.LogInformation("Initialize failed: already initialized.", LogNameShort);
            return;
        }

        await command.ModifyOriginalResponseAsync(message => message.Content += "\n Successfully initialized the database for your server!");
        await DiscordClientLogger.LogInformation($"Initialize successs", LogNameShort);
    }
}
