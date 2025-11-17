using DataLayer;
using DataLayer.Components;
using DataLayer.Model;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.RoleDependency;

public class RemoveDependencyFromRoleCommand : ISubCommand
{
    DiscordDbContext DbContext { get; } = Program.Services.GetRequiredService<DiscordDbContext>();
    private IDiscordClientLogger Logger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();

    public string CommandName => "remove_dependency_from_role";
    public string LogNameShort => "remRoleDepd";

    public ServicePresence AssociatedPresence => ServicePresence.None;
    PostCommandAction ICommand.PostCommandAction => PostCommandAction.DoNothing;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        ulong guildId = command.GetGuildId();

        if (parms["dependency_id"] is not string dependencyIdRaw || !Ulid.TryParse(dependencyIdRaw, out Ulid dependencyId)) throw new CommandHandlerException("The dependency Id could not be parsed.");
        if (parms["role"] is not SocketRole role) throw new CommandHandlerException("The given role could not be parsed.");

        int deleted = await DbContext.RoleWithDependencies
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

            await Logger.LogInformation($"Deleted link from dependency with Id: {dependencyId} and role with Id: {role.Id} for guild: {guildId}.", LogNameShort);
            return;
        }

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content = $"Couldn't find a dependency with Id {dependencyId} linked to {role.Mention} created in this server.";
        });

        await Logger.LogInformation($"Failed to delete link from dependency with Id: {dependencyId} and role with Id: {role.Id} for guild: {guildId} because it wasn't found.", LogNameShort);
    }
}
