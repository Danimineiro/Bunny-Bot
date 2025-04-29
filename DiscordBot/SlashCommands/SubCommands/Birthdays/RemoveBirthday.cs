using DataLayer.Components;
using DataLayer.Model.GlobalData.GlobalUsers;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Birthdays;

internal class RemoveBirthday : ISubCommand
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IServerDataService ServerDataService { get; } = Program.Services.GetRequiredService<IServerDataService>();

    public string CommandName => "remove";

    public string LogNameShort => "bday_rm";

    public PostCommandAction PostCommandAction => PostCommandAction.SaveServerAndTryRemovePresence;

    public ServicePresence AssociatedPresence => ServicePresence.BirthdayModule;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        if (command.GuildId is not ulong guildID)
        {
            throw new CommandHandlerException("I frew up");
        }
        
        ServerDataService.RemoveBirthdayEntryInGuild(guildID, command.User.Id);
        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content = "Removed your birthday successfully.";
        });

        await DiscordClientLogger.Log("Someone removed their b-day!", source: LogNameShort);
    }
}
