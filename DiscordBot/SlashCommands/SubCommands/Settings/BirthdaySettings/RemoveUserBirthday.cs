using DataLayer.Components;
using DataLayer.Model.GlobalData.GlobalEmotes;
using DataLayer.Model.GlobalData.GlobalUsers;
using Discord.WebSocket;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdayEmbed;

internal class RemoveUserBirthday : ISubCommand
{
    public string CommandName { get; } = "remove_user";

    public string LogNameShort { get; } = "BD_Rm_User";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.DoNothing;

    public ServicePresence AssociatedPresence { get; } = ServicePresence.None;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync();

        if (parms["user"] is not SocketGuildUser user) throw new CommandHandlerException("Couldn't parse the given user.");
        if (command.GuildId == null) throw new CommandHandlerException("Couldn't find the ID of the server that you are in.");

        await ActiveData.RemoveBirthdayEntryInGuild(command.GuildId.Value, user.Id);
        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content = $"Successfully removed the user from the server database! {ActiveData.RandomEmote(EmoteType.Happy)}";
        });
        await Logger.Log("A user birthday was removed from the database using a moderator command", source: LogNameShort);
    }
}
