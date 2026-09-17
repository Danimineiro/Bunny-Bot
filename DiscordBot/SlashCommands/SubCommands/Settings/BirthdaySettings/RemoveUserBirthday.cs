using DataLayer.Components.Services;
using DataLayer.Components.Services.Birthdays;
using DataLayer.Components.Services.Commands;
using DataLayer.Components.Services.Guild;
using DataLayer.Model.Guilds.Emotes;
using DataLayer.Utils;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class RemoveUserBirthday(IDiscordClientLogger DiscordClientLogger, IReactionEmoteService ReactionEmoteService, IBirthdayService BirthdayService) : IInjectableCommand<RemoveUserBirthday, SocketGuildUser>
{
    private const string LogNameShort = "RM_User_BS";
    public static string CommandName => "settings birthdays remove_user";

    async Task IInjectableCommand<RemoveUserBirthday, SocketGuildUser>.Run(SocketSlashCommand command, SocketGuildUser user)
    {
        await command.DeferAsync();

        ulong guildId = command.GetGuildId();
        await BirthdayService.RemoveUserBirthday(guildId, user.Id);

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content = $"Successfully removed the user birthday from the server database! {ReactionEmoteService.RandomEmote(guildId, EmoteType.Happy)}";
        });
        await DiscordClientLogger.Log("A user birthday was removed from the database using a moderator command", source: LogNameShort);
    }

    SocketGuildUser IInjectableCommand<RemoveUserBirthday, SocketGuildUser>.ValidateAndUnbox(Dictionary<string, object> parms)
    {
        if (parms["user"] is not SocketGuildUser user) throw new CommandHandlerException("Couldn't parse the given user.");
        return user;
    }
}
