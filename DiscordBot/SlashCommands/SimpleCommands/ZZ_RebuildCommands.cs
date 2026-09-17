using DataLayer.Components.Json;
using DataLayer.Components.Services;
using DataLayer.Components.Services.Commands;
using DataLayer.Utils;
using Discord;
using Discord.Net;
using Discord.WebSocket;
using DiscordBot.Properties;
using System.Reflection;
using System.Text;
using System.Text.Json;

namespace DiscordBot.SlashCommands.SimpleCommands;

internal sealed class ZZ_RebuildCommands(IDiscordClientLogger logger, IDiscordClient discordClient, LaunchVars launchVars, ICommandInformationService commands) : IInjectableCommand<ZZ_RebuildCommands>
{
    const string LogNameShort = "CMDBuilder";
    public static string CommandName { get; } = "rebuild_commands";

    bool IInjectableCommand.IsGlobalCommand => false;

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        StringBuilder rebuildLogResult = new();
        await command.DeferAsync(true);
        try
        {
            await BuildCommands(rebuildLogResult);
            commands.Clear();
        }
        finally
        {
            await command.ModifyOriginalResponseAsync(msg => msg.Content = rebuildLogResult.ToString());
            await logger.Log(rebuildLogResult, source: LogNameShort);
        }
    }

    private async Task BuildCommands(StringBuilder? rebuildLogResult = null)
    {
        rebuildLogResult ??= new();

        List<ApplicationCommandProperties> zz_commands = [];
        List<ApplicationCommandProperties> globalCommands = [];
        await foreach (SlashCommandBuilder? builder in CommandBuilder.SlashCommandBuilders(Resources.ResourceNames, Assembly.GetExecutingAssembly(), logger))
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

        await discordClient.BulkOverwriteGlobalApplicationCommand([.. globalCommands]);

        if (launchVars.ManagementServer == 0)
        {
            rebuildLogResult.AppendLine("The environment variable for the ID of the management guild could not be found!");
            return;
        }

        await (await discordClient.GetGuildAsync(launchVars.ManagementServer)).BulkOverwriteApplicationCommandsAsync([.. zz_commands]);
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
                    AppendSubGroupsAndSubCommands(rebuildLogResult, option.Options, nesting + 1);
                    break;
            }
        }
    }
}
