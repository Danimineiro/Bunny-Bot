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
    private IDiscordClientLogger Logger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        ulong guildId = command.GetGuildId();

        if (await DbContext.AutoRemovalSettings.FirstOrDefaultAsync(settings => settings.Guild.Id == guildId) is AutoRemovalSettings removalSettings)
        {
            removalSettings.AutoRemovalEnabled = false;
            await DbContext.SaveChangesAsync();
        }

        await Logger.LogInformation($"User with Id: {command.User.Id} disabled the auto removal system for guild with Id: {guildId}.", LogNameShort);

        Emote happyEmote = ReactionEmoteService.RandomEmote(guildId, EmoteType.Happy);
        ComponentBuilderV2 builder = CommandHelper.CreateSuccessMessageComponentBuilder("Successfully disabled autoremoval system.", happyEmote);
        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Flags = MessageFlags.ComponentsV2 | MessageFlags.Ephemeral;
            message.Components = builder.Build();
        });
    }
}
