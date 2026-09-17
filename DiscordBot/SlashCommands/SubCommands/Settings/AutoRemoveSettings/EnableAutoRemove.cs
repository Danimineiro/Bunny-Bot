using DataLayer;
using DataLayer.Components.Services;
using DataLayer.Components.Services.Commands;
using DataLayer.Components.Services.Guild;
using DataLayer.Model.Guilds.AutoRemove;
using DataLayer.Model.Guilds.Emotes;
using DataLayer.Model.Guilds.Generic;
using DataLayer.Utils;
using Discord;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.Settings.AutoRemoveSettings;

public class EnableAutoRemove(DiscordDbContext dbContext, IGuildSettingsService guildSettings, IReactionEmoteService emotes, IDiscordClientLogger logger) : IInjectableCommand<EnableAutoRemove>
{
    private const string LogNameShort = "AutoRmOn";
    public static string CommandName => "settings auto_remove enable";

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        ulong guildId = command.GetGuildId();

        IGuildSettings settings = await guildSettings.GetReadonlyGuildSettingsAsync(guildId);

        if (!settings.CanPostLogMessages(out string reason))
        {
            Emote sadEmote = emotes.RandomEmote(guildId, EmoteType.Sad);
            await command.ModifyOriginalResponseAsync(message => message.Content = $"Couldn't enable the AutoRemove system because of the following reason:\n`{reason}`. {sadEmote}");
            return;
        }

        AutoRemovalSettings removalSettings = await dbContext.GetOrCreateAutoRemovalSettings(guildId);
        removalSettings.AutoRemovalEnabled = true;
        await dbContext.SaveChangesAsync();

        await logger.LogInformation($"User with Id: {command.User.Id} enabled the auto removal system for guild with Id: {guildId}.", LogNameShort);

        Emote happyEmote = emotes.RandomEmote(guildId, EmoteType.Happy);
        ComponentBuilderV2 builder = InteractionHelper.CreateSuccessMessageComponentBuilder($"{true.ToEmote()} Successfully enabled autoremoval system.", happyEmote);
        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Flags = MessageFlags.ComponentsV2 | MessageFlags.Ephemeral;
            message.Components = builder.Build();
        });
    }
}
