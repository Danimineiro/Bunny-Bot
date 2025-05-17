using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Birthdays;

internal class NextBirthdays : ISubCommand
{
    public string CommandName { get; } = "next";

    public string LogNameShort { get; } = "NextBDs";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.DoNothing;

    public ServicePresence AssociatedPresence { get; } = ServicePresence.None;

    private DiscordSocketClient DiscordClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();
    private IGuildDataService ServerDataService { get; } = Program.Services.GetRequiredService<IGuildDataService>();
    private IBirthdayService BirthdayService { get; } = Program.Services.GetRequiredService<IBirthdayService>();

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync();

        ulong guildId = command.GetGuildId();
        GuildData serverData = ServerDataService.GetGuildData(guildId);

        List<GuildUserBirthday> birthdays = await BirthdayService.GetNextBirthdays(guildId).ConfigureAwait(false);

        if (birthdays.Count == 0)
        {
            await command.ModifyOriginalResponseAsync(message => message.Content = "There aren't any birthdays registered on this server.");
            return;
        }

        SocketGuild socketGuild = DiscordClient.GetGuild(guildId);

        string userMentions = GetUserMentions(socketGuild, birthdays.Select(birthday => birthday.User.Id));
        string birthdayQueryResultMessage = birthdays.Count switch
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
