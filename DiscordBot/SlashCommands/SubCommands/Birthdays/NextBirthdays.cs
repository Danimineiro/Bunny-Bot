using DataLayer.Components.Services.Birthdays;
using DataLayer.Components.Services.Commands;
using DataLayer.Model.Guilds.Birthdays;
using DataLayer.Utils;
using Discord;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.Birthdays;

internal class NextBirthdays(DiscordSocketClient client, IBirthdayService birthdays) : IInjectableCommand<NextBirthdays>
{
    private const string LogNameShort = "NextBDs";
    public static string CommandName => "birthday next";

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync();

        ulong guildId = command.GetGuildId();

        List<GuildUserBirthday> guildBirthdays = await birthdays.GetNextBirthdays(guildId).ConfigureAwait(false);

        if (guildBirthdays.Count == 0)
        {
            await command.ModifyOriginalResponseAsync(message => message.Content = "There aren't any birthdays registered on this server.");
            return;
        }

        SocketGuild socketGuild = client.GetGuild(guildId);

        string userMentions = GetUserMentions(socketGuild, guildBirthdays.Select(birthday => birthday.User.Id));
        string birthdayQueryResultMessage = guildBirthdays.Count switch
        {
            1 => $"The next registered birthday-haver is: {userMentions} 🎉🎉🎉",
            _ => $"The next registered birthday-havers are: {userMentions} 🎉🎉🎉"
        };

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.AllowedMentions = AllowedMentions.None;
            message.Content = birthdayQueryResultMessage + "\n-# Are you trying to prepare something?";
        });
    }

    private static string GetUserMentions(SocketGuild socketGuild, IEnumerable<ulong> userIds) => string.Join(", ", userIds.Select(userId => socketGuild.GetUser(userId)?.Mention ?? "Missing User"));
}
