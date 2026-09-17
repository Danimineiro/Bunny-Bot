using DataLayer;
using DataLayer.Components.Services;
using DataLayer.Components.Services.Commands;
using DataLayer.Utils;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;

namespace DiscordBot.SlashCommands.SubCommands.Settings.RoleDependency;

public class DeleteDependenciesCommand(DiscordDbContext dbContext, IDiscordClientLogger logger) : IInjectableCommand<DeleteDependenciesCommand, Ulid>
{
    private const string LogNameShort = "delRoleDepd";
    public static string CommandName => "settings role_dependencies delete_dependency";

    async Task IInjectableCommand<DeleteDependenciesCommand, Ulid>.Run(SocketSlashCommand command, Ulid dependencyId)
    {
        await command.DeferAsync(true);

        ulong guildId = command.GetGuildId();

        int deleted = await dbContext.RoleDependencies
            .Where(entity =>
                entity.Guild.Id == guildId &&
                entity.Id == dependencyId)
            .ExecuteDeleteAsync();

        if (deleted > 0)
        {
            await command.ModifyOriginalResponseAsync(message =>
            {
                message.Content = $"Deleted the dependency with Id {dependencyId} and related entries.";
            });

            await logger.LogInformation($"Deleted {deleted} dependency related rows for guild: {guildId}.", LogNameShort);
            return;
        }

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content = $"Couldn't find a dependency with Id {dependencyId} created in this server.";
        });

        await logger.LogInformation($"Attempted to delete dependency with Id {dependencyId}, but it was not found for guild: {guildId}.", LogNameShort);
    }

    Ulid IInjectableCommand<DeleteDependenciesCommand, Ulid>.ValidateAndUnbox(Dictionary<string, object> parms)
    {
        const string Message = "The dependency Id could not be parsed.";

        if (parms["dependency_id"] is not string dependencyIdRaw) throw new CommandHandlerException(Message);
        if (!Ulid.TryParse(dependencyIdRaw, out Ulid dependencyId)) throw new UserErrorException(Message, "Please check that the Id given was pasted correctly.");
        return dependencyId;
    }
}
