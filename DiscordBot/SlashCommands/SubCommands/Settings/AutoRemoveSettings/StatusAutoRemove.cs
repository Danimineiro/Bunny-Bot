using DataLayer;
using DataLayer.Components;
using DataLayer.Model;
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

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();

        IGuildSettings guildSettings = await GuildSettings.GetReadonlyGuildSettingsAsync(guildId);

        bool canLogMessages = guildSettings.CanPostLogMessages(out _);
        bool isEnabled = await DbContext.AutoRemovalSettings.AnyAsync(settings => settings.Guild.Id == guildId && settings.AutoRemovalEnabled);

        await command.ModifyOriginalResponseAsync(message => message.Content = $"# AutoRemoval Status\nLogging enabled: `{canLogMessages}`\nAuto Removal enabled: `{isEnabled}`");
    }
}
