using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBot.CommandHandlers
{
    internal class InitializeServer : ICommandHandler
    {
        public string CommandName { get; } = "init_server";

        public string LogNameShort { get; } = "InitDB";

        public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
        {
            await Logger.Log("Attempting to initialize the ServerData for a Guild", source: LogNameShort);
            if (command.GuildId is not ulong serverID)
            {
                await command.RespondAsync("Something went wrong: couldn't get the ID of your server.");
                await Logger.Log("Initialize Failed: GuildID was null", LogSeverity.Warning, source: LogNameShort);
                return;
            }

            if (ActiveServerDatas.ServerIDs.Contains(serverID))
            {
                await command.RespondAsync("Your server is already registered with the bot");
                await Logger.Log("Initialize failed: already initialized.", LogSeverity.Warning, source: LogNameShort);
                return;
            }

            await command.RespondAsync("Initializing Database...");
            await Logger.Log($"Initializing DB for Server with ID: {serverID}", source: LogNameShort);

            ActiveServerDatas.SetServer(serverID, new() { ServerID = serverID });

            await ActiveServerDatas.SaveServerData(serverID);

            await command.ModifyOriginalResponseAsync(ModifyMessage);
            await Logger.Log($"Initialize successs", source: LogNameShort);
        }

        private static void ModifyMessage(MessageProperties props)
        {
            props.Content += "\n Successfully initialized the database for your server!";
        }
    }
}
