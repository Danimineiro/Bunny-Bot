using DataLayer;
using DataLayer.Components.Services.Commands;
using DataLayer.Model.Guilds.RoleManagement.AutoRemoval;
using DataLayer.Utils;
using Discord.Rest;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Text;

namespace DiscordBot.SlashCommands.SubCommands.Settings.RoleDependency;

public class ListDependenciesCommand(DiscordSocketClient client, DiscordDbContext dbContext) : IInjectableCommand<ListDependenciesCommand>
{
    private const string LogNameShort = "lstRoleDepd";
    public static string CommandName => "settings role_dependencies list_dependencies";

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();

        SocketGuild guild = client.GetGuild(guildId);

        DataLayer.Model.Guilds.RoleManagement.AutoRemoval.RoleDependency[] dependencies = await dbContext.RoleDependencies
            .AsNoTracking()
            .Where(entity => entity.Guild.Id == guildId)
            .Include(entity => entity.DependantRoles)
            .ToArrayAsync();

        StringBuilder messageBuilder = new();

        bool addedSpacer = false;
        foreach (DataLayer.Model.Guilds.RoleManagement.AutoRemoval.RoleDependency dependency in dependencies)
        {
            if (!addedSpacer) addedSpacer = true;
            else messageBuilder.AppendLine();

            messageBuilder.AppendLine("## Dependency");
            messageBuilder.AppendLine($"Id: `{dependency.Id}`");
            messageBuilder.AppendLine($"Dependency Type: `{dependency.DependencyType}`");
            messageBuilder.AppendLine("Dependants:");

            foreach (RoleWithDependency roleWithDependency in dependency.DependantRoles)
            {
                RestRole role = await guild.GetRoleAsync(roleWithDependency.RoleId);
                messageBuilder.AppendLine($"\tRole Id: `{role.Id}`\tRole: {role.Mention}");
            }

            if (dependency.DependantRoles.Count == 0) messageBuilder.Append(" `N/A`");
        }

        if (dependencies.Length == 0)
        {
            await command.ModifyOriginalResponseAsync(message =>
            {
                message.Content = $"There is nothing to list for your server.";
            });

            return;
        }

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content = messageBuilder.ToString();
        });
    }
}
