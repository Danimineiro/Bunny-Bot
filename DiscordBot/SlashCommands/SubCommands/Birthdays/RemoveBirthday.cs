using DataLayer.Components.Services;
using DataLayer.Components.Services.Birthdays;
using DataLayer.Components.Services.Commands;
using DataLayer.Utils;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.Birthdays;

internal class RemoveBirthday(IDiscordClientLogger logger, IBirthdayService birthdays) : IInjectableCommand<RemoveBirthday>
{
    private const string LogNameShort = "bday_rm";
    public static string CommandName => "birthday remove";

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();

        await birthdays.RemoveUserBirthday(guildId, command.User.Id);

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content = "Removed your birthday successfully.";
        });

        await logger.Log("Someone removed their b-day!", source: LogNameShort);
    }
}
