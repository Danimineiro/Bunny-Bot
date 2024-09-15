using DataLayer.Components;
using DataLayer.Model.GlobalData.GlobalUsers;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.Birthdays
{
    internal class RemoveBDay : ISubCommandHandler
    {
        

        public string SubCommandName => "remove";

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
            await ActiveData.RemoveBirthdayEntryInGuild(guildID, command.User.Id);
            await command.ModifyOriginalResponseAsync(message=> 
            { 
                message.Content = "Removed your birthday!";
            });
            await Logger.Log("Someone removed their b-day!",source:LogNameShort);
        }
    }
}