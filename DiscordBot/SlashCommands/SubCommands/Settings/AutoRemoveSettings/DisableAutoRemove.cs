using DataLayer;
using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.AutoRemoveSettings;

public class DisableAutoRemove : ISubCommand
{
    public string CommandName => "disable";
    public string LogNameShort => "AutoRmDisable";

    public ServicePresence AssociatedPresence => ServicePresence.None;
    PostCommandAction ICommand.PostCommandAction => PostCommandAction.DoNothing;

    private DiscordDbContext DbContext { get; } = Program.Services.GetRequiredService<DiscordDbContext>();
    private IReactionEmoteService ReactionEmoteService { get; } = Program.Services.GetRequiredService<IReactionEmoteService>();

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        ulong guildId = command.GetGuildId();

        if (await DbContext.AutoRemovalSettings.FirstOrDefaultAsync(settings => settings.Guild.Id == guildId) is AutoRemovalSettings removalSettings)
        {
            removalSettings.AutoRemovalEnabled = false;
            await DbContext.SaveChangesAsync();
        }

        Emote happyEmote = ReactionEmoteService.RandomEmote(guildId, EmoteType.Happy);
        await command.ModifyOriginalResponseAsync(message => message.Content = $"Disabled Autoremoval system. {happyEmote}");
    }
}
