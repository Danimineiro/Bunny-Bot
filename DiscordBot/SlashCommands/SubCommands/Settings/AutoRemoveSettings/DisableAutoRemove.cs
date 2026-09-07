using DataLayer;
using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;

namespace DiscordBot.SlashCommands.SubCommands.Settings.AutoRemoveSettings;

public class DisableAutoRemove(DiscordDbContext dbContext, IDiscordClientLogger logger) : IInjectableCommand<DisableAutoRemove>
{
    private const string LogNameShort = "AutoRmDisable";
    public static string CommandName => "settings auto_remove disable";

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        ulong guildId = command.GetGuildId();

        if (await dbContext.AutoRemovalSettings.FirstOrDefaultAsync(settings => settings.Guild.Id == guildId) is AutoRemovalSettings removalSettings)
        {
            removalSettings.AutoRemovalEnabled = false;
            await dbContext.SaveChangesAsync();
        }

        await logger.LogInformation($"User with Id: {command.User.Id} disabled the auto removal system for guild with Id: {guildId}.", LogNameShort);

        ComponentBuilderV2 builder = InteractionHelper.CreateSuccessMessageComponentBuilder("Successfully disabled autoremoval system. :x:");
        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Flags = MessageFlags.ComponentsV2 | MessageFlags.Ephemeral;
            message.Components = builder.Build();
        });
    }
}
