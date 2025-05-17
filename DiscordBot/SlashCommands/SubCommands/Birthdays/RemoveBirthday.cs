using DataLayer.Components;
using DataLayer.Model;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Birthdays;

internal class RemoveBirthday : ISubCommand
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IBirthdayService BirthdayService { get; } = Program.Services.GetRequiredService<IBirthdayService>();

    public string CommandName => "remove";

    public string LogNameShort => "bday_rm";

    public PostCommandAction PostCommandAction => PostCommandAction.SaveServerAndTryRemovePresence;

    public ServicePresence AssociatedPresence => ServicePresence.BirthdayModule;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();

        await BirthdayService.RemoveUserBirthday(guildId, command.User.Id);

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content = "Removed your birthday successfully.";
        });

        await DiscordClientLogger.Log("Someone removed their b-day!", source: LogNameShort);
    }
}
