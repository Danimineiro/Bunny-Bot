using DataLayer.Components;
using DataLayer.Model.GlobalData.GlobalUsers;
using Discord;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SimpleCommands;

internal class InitializeServer : ICommandHandler
{
    public string CommandName { get; } = "init_server";

    public string LogNameShort { get; } = "InitDB";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.SaveServerData;

    public ServicePresence AssociatedPresence { get; } = ServicePresence.None;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await Logger.Log("Attempting to initialize the ServerData for a Guild", source: LogNameShort);
        if (command.GuildId is not ulong serverID)
        {
            await command.RespondAsync("Something went wrong: couldn't get the ID of your server.");
            await Logger.Log("Initialize Failed: GuildID was null", LogSeverity.Warning, source: LogNameShort);
            return;
        }

        if (!ActiveData.TryAddServer(serverID, new() { ServerID = serverID }))
        {
            await command.RespondAsync("Your server is already registered with the bot");
            await Logger.Log("Initialize failed: already initialized.", LogSeverity.Warning, source: LogNameShort);
            return;
        }

        await command.ModifyOriginalResponseAsync(ModifyMessage);
        await Logger.Log($"Initialize successs", source: LogNameShort);
    }

    private static void ModifyMessage(MessageProperties props)
    {
        props.Content += "\n Successfully initialized the database for your server!";
    }
}
