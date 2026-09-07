using DataLayer;
using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;

namespace DiscordBot.SlashCommands.SubCommands.Settings.AutoRemoveSettings;

public class EnableAutoRemove(DiscordDbContext dbContext, IGuildSettingsService guildSettings, IDBDiscordGuildService guilds, IReactionEmoteService emotes, IDiscordClientLogger logger) : IInjectableCommand<EnableAutoRemove>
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

        if (await dbContext.AutoRemovalSettings.FirstOrDefaultAsync(settings => settings.Guild.Id == guildId) is not AutoRemovalSettings removalSettings)
        {
            DiscordGuild guild = await guilds.GetGuild(guildId);
            removalSettings = new AutoRemovalSettings() { Guild = guild };
            dbContext.Add(removalSettings);
        }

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
