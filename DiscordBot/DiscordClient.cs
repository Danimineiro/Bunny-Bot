using DataLayer.Components;
using DataLayer.Components.Json;
using DataLayer.Model;
using Discord;
using Discord.Net;
using Discord.Rest;
using Discord.WebSocket;
using DiscordBot.CommandHandlers;
using DiscordBot.Properties;
using System.Reflection;
using System.Text.Json;

namespace DiscordBot
{
    public sealed class DiscordClient : IDisposable, IAsyncDisposable
    {
        public static DiscordSocketConfig SocketConfig { get; } = new()
        {
            AlwaysDownloadDefaultStickers = true,
            AlwaysDownloadUsers = true,
            AlwaysResolveStickers = true,
            GatewayIntents = GatewayIntents.GuildMembers,
            LogLevel = LogSeverity.Info
        };

        public static DiscordClient Client { get; private set; } = new();

        public DiscordSocketClient SocketClient { get; }

        private DiscordClient()
        {
            SocketClient = new(SocketConfig);
            SocketClient.Log += Logger.Log;
            SocketClient.Ready += CMDBuilder;
            SocketClient.Ready += DownloadMembers;
            SocketClient.GuildMembersDownloaded += GuildMembersDownloaded;
        }

        public static SocketGuild GetGuild(ulong serverID) => Client.SocketClient.GetGuild(serverID);

        private async Task DownloadMembers()
        {
            foreach (ulong id in ActiveServerDatas.ServerIDs)
            {
                await Logger.Log($"Downloading Users for guild: {id}", source: "DCClient");
                SocketGuild guild = SocketClient.GetGuild(id);

                if (guild == null) return;
                await guild.DownloadUsersAsync();
            }
        }

        private async Task GuildMembersDownloaded(SocketGuild arg)
        {
            await Logger.Log($"Downloaded Users", source: "DCClient");

            await foreach(IReadOnlyCollection<IGuildUser>? collection in arg.GetUsersAsync())
            {
                if (collection == null) continue;

                foreach(IGuildUser guildUser in collection)
                {
                    await Logger.Log($"Detected User: {guildUser.DisplayName} with ID {guildUser.Id}", source: "DCClient");
                }
            }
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

        public async Task CMDBuilder()
        {
            Assembly running = Assembly.GetExecutingAssembly();

            Type[] types = running.GetTypes();
            int typeCount = types.Length;

            for (int i = 0; i < typeCount; i++)
            {
                Type type = types[i];
                Type interfaceType = typeof(ICommandHandler);
                if (!interfaceType.IsAssignableFrom(type) || type.IsInterface) continue;

                if (Activator.CreateInstance(type) is not ICommandHandler handler) continue;

                SocketClient.SlashCommandExecuted += handler.ExecuteCommand;
                await Logger.Log($"Deserialized Command with name: {handler.CommandName}", LogSeverity.Info, source: "CMDBuilder");
            }

            await foreach(SlashCommandBuilder? builder in CommandBuilder.SlashCommandBuilders(Resources.ResourceNames, running))
            {
                if (builder == null) return;
                try
                {
                    await SocketClient.CreateGlobalApplicationCommandAsync(builder.Build());
                    await Logger.Log($"Build command with name: {builder.Name}", LogSeverity.Info, source: "CMDBuilder");
                }
                catch (HttpException ex)
                {

                    await Logger.Log($"Error building command: {builder.Name}:\n{JsonSerializer.Serialize(ex.Errors)}", LogSeverity.Critical, source: "CMDBuilder");
                }
            }
        }
    }
}
