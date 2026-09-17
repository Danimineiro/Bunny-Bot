using DataLayer;
using DataLayer.Components.Services;
using DataLayer.Components.Services.Commands;
using DataLayer.Model.Guilds.AutoRemove;
using DataLayer.Utils;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.Settings.AutoRemoveSettings;

public class DisableAutoRemove(DiscordDbContext dbContext, IDiscordClientLogger logger) : IInjectableCommand<DisableAutoRemove>
{
    private const string LogNameShort = "AutoRmDisable";
    public static string CommandName => "settings auto_remove disable";

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        ulong guildId = command.GetGuildId();

        AutoRemovalSettings settings = await dbContext.GetOrCreateAutoRemovalSettings(guildId);
        settings.AutoRemovalEnabled = false;
        await dbContext.SaveChangesAsync();

        await logger.LogInformation($"User with Id: {command.User.Id} disabled the auto removal system for guild with Id: {guildId}.", LogNameShort);

        await command.RespondWithSuccess("Successfully disabled autoremoval system. :x:");
    }
}
