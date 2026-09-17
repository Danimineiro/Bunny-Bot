using DataLayer;
using DataLayer.Components.Services;
using DataLayer.Components.Services.Commands;
using DataLayer.Utils;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;

namespace DiscordBot.SlashCommands.SubCommands.Settings.RoleDependency;

public class RemoveDependencyFromRoleCommand(DiscordDbContext dbContext, IDiscordClientLogger logger) : IInjectableCommand<RemoveDependencyFromRoleCommand>
{
    private const string LogNameShort = "RemRoleDepd";
    public static string CommandName => "settings role_dependencies remove_dependency_from_role";

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        ulong guildId = command.GetGuildId();

        if (parms["dependency_id"] is not string dependencyIdRaw || !Ulid.TryParse(dependencyIdRaw, out Ulid dependencyId)) throw new UserErrorException("The dependency Id could not be parsed.", "Please check that the Id given was pasted correctly.");
        if (parms["role"] is not SocketRole role) throw new CommandHandlerException("The given role could not be parsed.");

        int deleted = await dbContext.RoleWithDependencies
            .Where(entity =>
                entity.Guild.Id == guildId &&
                entity.RoleId == role.Id
                )
            .ExecuteDeleteAsync();

        if (deleted > 0)
        {
            await command.ModifyOriginalResponseAsync(message =>
            {
                message.Content = $"Deleted the link between the dependency with Id {dependencyId} and {role.Mention} related entries.";
            });

            await logger.LogInformation($"Deleted link from dependency with Id: {dependencyId} and role with Id: {role.Id} for guild: {guildId}.", LogNameShort);
            return;
        }

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content = $"Couldn't find a dependency with Id {dependencyId} linked to {role.Mention} created in this server.";
        });

        await logger.LogInformation($"Failed to delete link from dependency with Id: {dependencyId} and role with Id: {role.Id} for guild: {guildId} because it wasn't found.", LogNameShort);
    }
}
