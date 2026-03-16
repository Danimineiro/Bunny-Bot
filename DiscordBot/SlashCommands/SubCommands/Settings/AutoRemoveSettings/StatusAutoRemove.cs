using DataLayer;
using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.AutoRemoveSettings;

public class StatusAutoRemove : ISubCommand
{
    public string CommandName => "status";
    public string LogNameShort => "AutoRmStatus";

    public ServicePresence AssociatedPresence => ServicePresence.None;
    PostCommandAction ICommand.PostCommandAction => PostCommandAction.DoNothing;

    private DiscordDbContext DbContext { get; } = Program.Services.GetRequiredService<DiscordDbContext>();
    private IGuildSettingsService GuildSettings { get; } = Program.Services.GetRequiredService<IGuildSettingsService>();
    private IReactionEmoteService ReactionEmoteService { get; } = Program.Services.GetRequiredService<IReactionEmoteService>();

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();

        IGuildSettings guildSettings = await GuildSettings.GetReadonlyGuildSettingsAsync(guildId);

        bool canLogMessages = guildSettings.CanPostLogMessages(out _);
        bool isEnabled = await DbContext.AutoRemovalSettings.AnyAsync(settings => settings.Guild.Id == guildId && settings.AutoRemovalEnabled);

        Emote hypeEmote = ReactionEmoteService.RandomEmote(guildId, EmoteType.Hype);
        string content = $"{canLogMessages.ToEmote()} Logging enabled\n{isEnabled.ToEmote()} Auto removal system enabled";

        ComponentBuilderV2 builder = CommandHelper.CreateSuccessMessageComponentBuilder("Auto removal system status", content, hypeEmote);
        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Flags = MessageFlags.ComponentsV2 | MessageFlags.Ephemeral;
            message.Components = builder.Build();
        });
    }
}
