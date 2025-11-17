using DataLayer;
using DataLayer.Components;
using DataLayer.Model;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.RoleDependency;

public class AddDependencyToRoleCommand : ISubCommand
{
    private DiscordDbContext DbContext { get; } = Program.Services.GetRequiredService<DiscordDbContext>();
    private IDiscordClientLogger Logger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();

    public string CommandName => "add_dependency_to_role";
    public string LogNameShort => "AddDepToRole";

    public ServicePresence AssociatedPresence => ServicePresence.None;
    PostCommandAction ICommand.PostCommandAction => PostCommandAction.DoNothing;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        ulong guildId = command.GetGuildId();

        DataLayer.Model.RoleDependency dependency = await TryGetRoleDependency(guildId, parms);

        if (parms["role"] is not SocketRole role) throw new CommandHandlerException("The given role could not be parsed.");

        bool roleDependencyExists = await DbContext.RoleWithDependencies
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

            await Logger.LogInformation($"Failed to add a {dependency.DependencyType} dependency {dependency.Id} to {role.Mention} in guild: {guildId} because it already existed.", LogNameShort);
            return;
        }

        DiscordGuild guild = await DbContext.DiscordGuilds.FirstAsync(guild => guild.Id == guildId);

        RoleWithDependency roleWithDependency = new(role.Id)
        {
            Guild = await DbContext.DiscordGuilds.FirstAsync(guild => guild.Id == guildId),
            RoleDependency = dependency
        };

        DbContext.RoleWithDependencies.Add(roleWithDependency);
        await DbContext.SaveChangesAsync();

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content = $"Added the {dependency.DependencyType} dependency {dependency.Id} to {role.Mention}.";
        });

        await Logger.LogInformation($"Added a {dependency.DependencyType} dependency {dependency.Id} to {role.Mention} in guild: {guildId}.", LogNameShort);
    }

    private async Task<DataLayer.Model.RoleDependency> TryGetRoleDependency(ulong guildId, Dictionary<string, object> parms)
    {
        if (parms["dependency_id"] is not string dependencyIdRaw || !Ulid.TryParse(dependencyIdRaw, out Ulid dependencyId)) throw new CommandHandlerException("The dependency Id could not be parsed.");

        return await DbContext.RoleDependencies
            .FirstOrDefaultAsync(entity =>
                entity.Guild.Id == guildId &&
                entity.Id == dependencyId
                ) ?? throw new CommandHandlerException($"A role dependency with an Id of '{dependencyId}' could not be found.");
    }
}
