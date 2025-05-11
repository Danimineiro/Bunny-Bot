using DataLayer.Components;
using DataLayer.Model;
using DataLayer.Model.ServiceModules.Birthdays;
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
    private IGuildSettingsService SettingsService { get; } = Program.Services.GetRequiredService<IGuildSettingsService>();

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync();

        ulong guildId = command.GetGuildId();
        GuildData serverData = ServerDataService.GetGuildData(guildId);
        BirthdayModule birthdayModule = serverData.BirthdayModule;

        if (birthdayModule.Birthdays.Count == 0)
        {
            await command.ModifyOriginalResponseAsync(message => message.Content = "There aren't any birthdays registered on this server...");
            return;
        }

        DateTimeOffset time = await SettingsService.GetGuildDateTimeOffsetAsync(guildId);
        Birthday today = Birthday.Create(time.Month, time.Day);

        Birthday next = birthdayModule.GetBirthdayAfter(today);

        SocketGuild socketGuild = DiscordClient.GetGuild(guildId);

        string birthdayQueryResultMessage = string.Join(", ", next.UserIDs.Select(userID => socketGuild.GetUser(userID)?.Mention ?? "Missing User"));
        
        birthdayQueryResultMessage = next.UserIDs.Count switch
        {
            1 => $"The next registered birthday-haver is: {birthdayQueryResultMessage} 🎉🎉🎉",
            _ => $"The next registered birthday-havers are: {birthdayQueryResultMessage} 🎉🎉🎉"
        };

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.AllowedMentions = AllowedMentions.None;
            message.Content = birthdayQueryResultMessage + "\n-# Are you trying to prepare something?";
        });
    }
}
