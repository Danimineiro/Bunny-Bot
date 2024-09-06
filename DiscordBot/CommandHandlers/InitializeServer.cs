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

        public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
        {
            await Logger.Log("Attempting to initialize the ServerData for a Guild", LogSeverity.Info, source: "InitDB");
            if (command.GuildId is not ulong serverID)
            {
                await command.RespondAsync("Something went wrong: couldn't get the ID of your server.");
                await Logger.Log("Initialize Failed: GuildID was null", LogSeverity.Warning, source: "InitDB");
                return;
            }

            if (ActiveServerDatas.ServerDatas.ContainsKey(serverID))
            {
                await command.RespondAsync("Your server is already registered with the bot");
                await Logger.Log("Initialize failed: already initialized.", LogSeverity.Warning, source: "InitDB");
                return;
            }

            await command.RespondAsync("Initializing Database...");
            await Logger.Log($"Initializing DB for Server with ID: {serverID}", source: "InitDB");

            ActiveServerDatas.ServerDatas[serverID] = new()
            {
                ServerID = serverID
            };

            await ActiveServerDatas.SaveServerData(serverID);

            await command.ModifyOriginalResponseAsync(ModifyMessage);
            await Logger.Log($"Initialize successs", source: "InitDB");
        }

        private static void ModifyMessage(MessageProperties props)
        {
            props.Content += "\n Successfully initialized the database for your server!";
        }
    }
}
