using DataLayer.Components.Services;
using DataLayer.Components.Services.Birthdays;
using DataLayer.Components.Services.Commands;
using DataLayer.Components.Services.Guild;
using DataLayer.Model.Guilds.Emotes;
using DataLayer.Utils;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class SetBirthdayRole(DiscordSocketClient client, IBirthdayService birthdays, IReactionEmoteService emotes, IDiscordClientLogger logger) : IInjectableCommand<SetBirthdayRole>
{
    private const string LogNameShort = "BDSettings";
    public static string CommandName => "settings birthdays set_temporary_role";

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();

        if (await birthdays.GetGuildBirthdayRoleId(guildId) is ulong roleId)
        {
            SocketRole socketRole = client.GetGuild(guildId).GetRole(roleId);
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
        await birthdays.ChangeBirthdaySettings(guildId, settings =>
        {
            settings.BirthdayTempRoleId = role.Id;
        });

        await logger.LogInformation($"Set the temporary birthday role for guild with id: {guildId} to rold with id: {role.Id}", LogNameShort);
        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content = $"Set the temporary birthday role to {role.Mention}. {emotes.RandomEmote(guildId, EmoteType.Hype)}";
        });
    }

    private async Task RemoveBirthdayRole(SocketSlashCommand command, ulong guildId)
    {
        await birthdays.ChangeBirthdaySettings(guildId, settings =>
        {
            settings.BirthdayTempRoleId = null;
        });

        await logger.LogInformation($"Removed the temporary birthday role for guild with id: {guildId}.", LogNameShort);
        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content = $"Removed the temporary birthday role. {emotes.RandomEmote(guildId, EmoteType.Happy)}";
        });
    }
}
