using DataLayer.Components;
using Discord;
using Discord.WebSocket;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBot
{
    internal sealed class DiscordClient : IDisposable, IAsyncDisposable
    {
        public static DiscordSocketConfig SocketConfig { get; } = new()
        {
            AlwaysDownloadDefaultStickers = true,
            AlwaysDownloadUsers = true,
            AlwaysResolveStickers = true,
            GatewayIntents = GatewayIntents.GuildMembers
        };

        public static DiscordClient Client { get; private set; } = new();

        public DiscordSocketClient SocketClient { get; }

        private DiscordClient() 
        {
            SocketClient = new(SocketConfig);
            SocketClient.Log += Logger.Log;
        }

        public static void SetupOrReset()
        {
            Client?.Dispose();
            Client = new();
        }

        public async static ValueTask SetupOrResetAsync()
        {
            await Client.DisposeAsync();
            Client = new();
        }

        public Task LoginAsync() => SocketClient.LoginAsync(TokenType.Bot, Environment.GetEnvironmentVariable("Token"));

        public Task StartAsync() => SocketClient.StartAsync();

        public void Dispose() => SocketClient.Dispose();

        public ValueTask DisposeAsync() => SocketClient.DisposeAsync();
    }
}
