using DataLayer;
using DataLayer.Model;
using Discord.Rest;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Data;
using System.Text;

namespace DiscordBot.SlashCommands.SubCommands.Settings.RoleDependency;

public class ListDependenciesCommand : ISubCommand
{
    private DiscordSocketClient DiscordClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();
    private DiscordDbContext DbContext { get; } = Program.Services.GetRequiredService<DiscordDbContext>();

    public string CommandName => "list_dependencies";
    public string LogNameShort => "lstRoleDepd";

    public ServicePresence AssociatedPresence => ServicePresence.None;
    PostCommandAction ICommand.PostCommandAction => PostCommandAction.DoNothing;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();

        SocketGuild guild = DiscordClient.GetGuild(guildId);

        DataLayer.Model.RoleDependency[] dependencies = await DbContext.RoleDependencies
            .AsNoTracking()
            .Where(entity => entity.Guild.Id == guildId)
            .Include(entity => entity.DependantRoles)
            .ToArrayAsync();

        StringBuilder messageBuilder = new();

        bool addedSpacer = false;
        foreach (DataLayer.Model.RoleDependency dependency in dependencies)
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
