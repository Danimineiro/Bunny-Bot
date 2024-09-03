using DataLayer.Components;
using Discord;
using Discord.Net;
using Discord.WebSocket;
using Newtonsoft.Json;
using System.Reflection;

namespace DiscordBot
{
    public sealed class DiscordClient : IDisposable, IAsyncDisposable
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
            SocketClient.Ready += ClientReady;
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

        public async Task ClientReady()
        {
            await Logger.Log("Building slash commands", logSeverity: LogSeverity.Critical);

            Assembly running = Assembly.GetExecutingAssembly();
            List<SlashCommandBuilder> commandBuilders = [];
            foreach (Type type in running.GetTypes())
            {
                if (type==typeof(CommandAbstract) || !typeof(CommandAbstract).IsAssignableFrom(type)) continue;
                if (Activator.CreateInstance(type) is not CommandAbstract command) continue;

                SlashCommandBuilder builder = new();
                builder.WithName(command.Name);
                builder.WithDescription(command.Description);
                builder.AddOptions(command.Options);
                builder.ContextTypes = command.ContextTypes;
                builder.DefaultMemberPermissions = command.PermissionRequirements;
                await Logger.Log($"Building command {command.Name}", logSeverity: LogSeverity.Info);
                commandBuilders.Add(builder);
                try
                {
                    command.PreSetup(this);
                    if(command.IsGlobal)
                        await SocketClient.CreateGlobalApplicationCommandAsync(builder.Build());

                    SocketClient.SlashCommandExecuted += command.HandleCommand;
                    command.PostSetup(this);
                }
                catch (HttpException ex)
                {
                    
                    await Logger.Log($"Error building command: {command.Name}:\n{System.Text.Json.JsonSerializer.Serialize(ex.Errors)}",logSeverity:LogSeverity.Critical);
                }
            }
            
       /*     foreach (SocketGuild guild in SocketClient.Guilds)
            {

            }*/
        }
    }
}
