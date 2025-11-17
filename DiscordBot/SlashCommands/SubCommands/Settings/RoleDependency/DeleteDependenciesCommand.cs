using DataLayer;
using DataLayer.Components;
using DataLayer.Model;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.RoleDependency;

public class DeleteDependenciesCommand : ISubCommand
{
    DiscordDbContext DbContext { get; } = Program.Services.GetRequiredService<DiscordDbContext>();
    private IDiscordClientLogger Logger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();

    public string CommandName => "delete_dependency";
    public string LogNameShort => "delRoleDepd";

    public ServicePresence AssociatedPresence => ServicePresence.None;
    PostCommandAction ICommand.PostCommandAction => PostCommandAction.DoNothing;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        ulong guildId = command.GetGuildId();

        if (parms["dependency_id"] is not string dependencyIdRaw || !Ulid.TryParse(dependencyIdRaw, out Ulid dependencyId)) throw new CommandHandlerException("The dependency Id could not be parsed.");

        int deleted = await DbContext.RoleDependencies
            .Where(entity =>
                entity.Guild.Id == guildId &&
                entity.Id == dependencyId
                )
            .ExecuteDeleteAsync();

        if (deleted > 0)
        {
            await command.ModifyOriginalResponseAsync(message =>
            {
                message.Content = $"Deleted the dependency with Id {dependencyId} and related entries.";
            });

            await Logger.LogInformation($"Deleted {deleted} dependency related rows for guild: {guildId}.", LogNameShort);
            return;
        }

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content = $"Couldn't find a dependency with Id {dependencyId} created in this server.";
        });

        await Logger.LogInformation($"Attempted to delete dependency with Id {dependencyId}, but it was not found for guild: {guildId}.", LogNameShort);
    }
}
