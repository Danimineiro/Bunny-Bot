using DataLayer.Components;
using DataLayer.Model;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;
internal class SetBirthdayRole : ISubCommand
{
    public string CommandName { get; } = "set_temporary_role";
    public string LogNameShort { get; } = "BDSettings";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.DoNothing;
    public ServicePresence AssociatedPresence { get; } = ServicePresence.None;

    private IBirthdayService BirthdayService { get; } = Program.Services.GetRequiredService<IBirthdayService>();
    private IReactionEmoteService ReactionEmoteService { get; } = Program.Services.GetRequiredService<IReactionEmoteService>();
    private IDiscordClientLogger Logger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private DiscordSocketClient DiscordClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();

        if (await BirthdayService.GetGuildBirthdayRoleId(guildId) is ulong roleId)
        {
            SocketRole socketRole = DiscordClient.GetGuild(guildId).GetRole(roleId);
            foreach (SocketGuildUser user in socketRole.Members)
            {
                await user.RemoveRoleAsync(socketRole);
            }
        }

        if (!parms.TryGetValue("birthday_role", out object? roleObj))
        {
            await RemoveBirthdayRole(command, guildId);
            return;
        }

        if (roleObj is not SocketRole role) throw new CommandHandlerException("The given role could not be parsed.");
        await AddBirthdayRole(command, guildId, role);
    }

    private async Task AddBirthdayRole(SocketSlashCommand command, ulong guildId, SocketRole role)
    {
        await BirthdayService.ChangeBirthdaySettings(guildId, settings =>
        {
            settings.BirthdayTempRoleId = role.Id;
        });

        await Logger.LogInformation($"Set the temporary birthday role for guild with id: {guildId} to rold with id: {role.Id}", LogNameShort);
        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content = $"Set the temporary birthday role to {role.Mention}. {ReactionEmoteService.RandomEmote(guildId, EmoteType.Hype)}";
        });
    }

    private async Task RemoveBirthdayRole(SocketSlashCommand command, ulong guildId)
    {
        await BirthdayService.ChangeBirthdaySettings(guildId, settings =>
        {
            settings.BirthdayTempRoleId = null;
        });

        await Logger.LogInformation($"Removed the temporary birthday role for guild with id: {guildId}.", LogNameShort);
        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content = $"Removed the temporary birthday role. {ReactionEmoteService.RandomEmote(guildId, EmoteType.Happy)}";
        });
    }
}
