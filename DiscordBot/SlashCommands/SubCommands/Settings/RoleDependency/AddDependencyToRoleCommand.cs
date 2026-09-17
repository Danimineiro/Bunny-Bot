using DataLayer;
using DataLayer.Components.Services;
using DataLayer.Components.Services.Commands;
using DataLayer.Model.Guilds;
using DataLayer.Model.Guilds.RoleManagement.AutoRemoval;
using DataLayer.Utils;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;

namespace DiscordBot.SlashCommands.SubCommands.Settings.RoleDependency;

public class AddDependencyToRoleCommand(DiscordDbContext dbContext, IDiscordClientLogger logger) : IInjectableCommand<AddDependencyToRoleCommand>
{
    private const string LogNameShort = "AddDepToRole";
    public static string CommandName => "settings role_dependencies add_dependency_to_role";

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        ulong guildId = command.GetGuildId();

        DataLayer.Model.Guilds.RoleManagement.AutoRemoval.RoleDependency dependency = await TryGetRoleDependency(guildId, parms);

        if (parms["role"] is not SocketRole role) throw new CommandHandlerException("The given role could not be parsed.");

        bool roleDependencyExists = await dbContext.RoleWithDependencies
            .AnyAsync(entity =>
                entity.Guild.Id == guildId &&
                entity.RoleId == role.Id &&
                entity.RoleDependency.Id == dependency.Id);

        if (roleDependencyExists)
        {
            await command.ModifyOriginalResponseAsync(message =>
            {
                message.Content = $"Couldn't add the dependency to {role.Mention} because it already exists.";
            });

            await logger.LogInformation($"Failed to add a {dependency.DependencyType} dependency {dependency.Id} to {role.Mention} in guild: {guildId} because it already existed.", LogNameShort);
            return;
        }

        DiscordGuild guild = await dbContext.DiscordGuilds.FirstAsync(guild => guild.Id == guildId);

        RoleWithDependency roleWithDependency = new(role.Id)
        {
            Guild = await dbContext.DiscordGuilds.FirstAsync(guild => guild.Id == guildId),
            RoleDependency = dependency
        };

        dbContext.RoleWithDependencies.Add(roleWithDependency);
        await dbContext.SaveChangesAsync();

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content = $"Added the {dependency.DependencyType} dependency {dependency.Id} to {role.Mention}.";
        });

        await logger.LogInformation($"Added a {dependency.DependencyType} dependency {dependency.Id} to {role.Mention} in guild: {guildId}.", LogNameShort);
    }

    private async Task<DataLayer.Model.Guilds.RoleManagement.AutoRemoval.RoleDependency> TryGetRoleDependency(ulong guildId, Dictionary<string, object> parms)
    {
        if (parms["dependency_id"] is not string dependencyIdRaw || !Ulid.TryParse(dependencyIdRaw, out Ulid dependencyId)) throw new UserErrorException("The dependency Id could not be parsed.", "Please check that the Id given was correctly formed.");

        return await dbContext.RoleDependencies
            .FirstOrDefaultAsync(entity =>
                entity.Guild.Id == guildId &&
                entity.Id == dependencyId
                ) ?? throw new UserErrorException($"A role dependency with an Id of '{dependencyId}' could not be found.");
    }
}
