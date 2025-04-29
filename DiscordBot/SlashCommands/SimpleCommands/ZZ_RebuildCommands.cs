using DataLayer.Components;
using DataLayer.Components.Json;
using DataLayer.Model;
using DataLayer.Model.GlobalData.GlobalUsers;
using Discord;
using Discord.Net;
using Discord.WebSocket;
using DiscordBot.Properties;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;
using System.Text;
using System.Text.Json;

namespace DiscordBot.SlashCommands.SimpleCommands;

internal sealed class ZZ_RebuildCommands : ICommandHandler
{
    private static IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private static IDiscordClient DiscordClient { get; } = Program.Services.GetRequiredService<IDiscordClient>();

    private static LaunchVars LaunchVars { get; } = Program.Services.GetRequiredService<LaunchVars>();

    public string CommandName { get; } = "rebuild_commands";

    public string LogNameShort { get; } = "CMDBuilder";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.DoNothing;

    public ServicePresence AssociatedPresence { get; } = ServicePresence.None;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        StringBuilder rebuildLogResult = new();
        await command.DeferAsync(true);
        try
        {
            await BuildCommands(rebuildLogResult);
        }
        finally
        {
            await command.ModifyOriginalResponseAsync(msg => msg.Content = rebuildLogResult.ToString());
            await DiscordClientLogger.Log(rebuildLogResult, source: LogNameShort);
        }
    }

    private static async Task BuildCommands(StringBuilder? rebuildLogResult = null)
    {
        rebuildLogResult ??= new();

        List<ApplicationCommandProperties> zz_commands = [];
        List<ApplicationCommandProperties> globalCommands = [];
        await foreach (SlashCommandBuilder? builder in CommandBuilder.SlashCommandBuilders(Resources.ResourceNames, Assembly.GetExecutingAssembly(), DiscordClientLogger))
        {
            if (builder == null) return;
            try
            {
                if (builder.Name is ['z', 'z', '_', .. string name])
                {
                    builder.Name = name;
                    zz_commands.Add(builder.Build());
                    rebuildLogResult.AppendLine($"Build management command with name: {builder.Name}");
                    AppendSubGroupsAndSubCommands(rebuildLogResult, builder.Options);
                    continue;
                }

                globalCommands.Add(builder.Build());
                rebuildLogResult.AppendLine($"Build command with name: {builder.Name}");
                AppendSubGroupsAndSubCommands(rebuildLogResult, builder.Options);
            }
            catch (HttpException ex)
            {
                rebuildLogResult.AppendLine($"Error building command: {builder.Name}:\n{JsonSerializer.Serialize(ex.Errors)}");
            }
        }

        await DiscordClient.BulkOverwriteGlobalApplicationCommand([.. globalCommands]);

        if (LaunchVars.ManagementServer == 0)
        {
            rebuildLogResult.AppendLine("The environment variable for the ID of the management guild could not be found!");
            return;
        }

        await (await DiscordClient.GetGuildAsync(LaunchVars.ManagementServer)).BulkOverwriteApplicationCommandsAsync([.. zz_commands]);
    }

    private static void AppendSubGroupsAndSubCommands(StringBuilder rebuildLogResult, List<SlashCommandOptionBuilder>? options, int nesting = 1)
    {
        if (options == null) return;

        foreach (SlashCommandOptionBuilder option in options)
        {
            switch (option.Type)
            {
                case ApplicationCommandOptionType.SubCommand:
                    rebuildLogResult.AppendLine($"{new string('\t', nesting)}With SubCommand: {option.Name}");
                    break;

                case ApplicationCommandOptionType.SubCommandGroup:
                    rebuildLogResult.AppendLine($"{new string('\t', nesting)}With SubCommandGroup: {option.Name}");
                    AppendSubGroupsAndSubCommands(rebuildLogResult, option.Options, ++nesting);
                    break;
            }
        }
    }
}
