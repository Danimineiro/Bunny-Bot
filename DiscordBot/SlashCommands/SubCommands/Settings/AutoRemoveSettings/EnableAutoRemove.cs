using DataLayer;
using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;

namespace DiscordBot.SlashCommands.SubCommands.Settings.AutoRemoveSettings;

public class EnableAutoRemove : ISubCommand
{
    public string CommandName => "enable";
    public string LogNameShort => "AutoRmOn";

    public ServicePresence AssociatedPresence => ServicePresence.None;
    PostCommandAction ICommand.PostCommandAction => PostCommandAction.DoNothing;

    private DiscordDbContext DbContext { get; } = Program.Services.GetRequiredService<DiscordDbContext>();
    private IGuildSettingsService GuildSettings { get; } = Program.Services.GetRequiredService<IGuildSettingsService>();
    private IDBDiscordGuildService GuildService { get; } = Program.Services.GetRequiredService<IDBDiscordGuildService>();
    private IReactionEmoteService ReactionEmoteService { get; } = Program.Services.GetRequiredService<IReactionEmoteService>();
    private IDiscordClientLogger Logger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        ulong guildId = command.GetGuildId();

        IGuildSettings guildSettings = await GuildSettings.GetReadonlyGuildSettingsAsync(guildId);

        if (!guildSettings.CanPostLogMessages(out string reason))
        {
            Emote sadEmote = ReactionEmoteService.RandomEmote(guildId, EmoteType.Sad);
            await command.ModifyOriginalResponseAsync(message => message.Content = $"Couldn't enable the AutoRemove system because of the following reason:\n`{reason}`. {sadEmote}");
            return;
        }

        if (await DbContext.AutoRemovalSettings.FirstOrDefaultAsync(settings => settings.Guild.Id == guildId) is not AutoRemovalSettings removalSettings)
        {
            DiscordGuild guild = await GuildService.GetGuild(guildId);
            removalSettings = new AutoRemovalSettings() { Guild = guild };
            DbContext.Add(removalSettings);
        }

        removalSettings.AutoRemovalEnabled = true;
        await DbContext.SaveChangesAsync();

        await Logger.LogInformation($"User with Id: {command.User.Id} enabled the auto removal system for guild with Id: {guildId}.", LogNameShort);

        Emote happyEmote = ReactionEmoteService.RandomEmote(guildId, EmoteType.Happy);
        ComponentBuilderV2 builder = CommandHelper.CreateSuccessMessageComponentBuilder($"{true.ToEmote()} Successfully enabled autoremoval system.", happyEmote);
        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Flags = MessageFlags.ComponentsV2 | MessageFlags.Ephemeral;
            message.Components = builder.Build();
        });
    }
}
