using DataLayer;
using DataLayer.Components;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;

namespace DiscordBot.SlashCommands.SimpleCommands;

public class ZZ_TestCommand(DiscordDbContext context) : IInjectableCommand<ZZ_TestCommand>
{
    public static string CommandName => "test_command";

    bool IInjectableCommand.IsGlobalCommand => false;

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        int guilds = await context.DiscordGuilds.CountAsync();
        await command.RespondAsync($"We have {guilds} guilds.");
    }
}
