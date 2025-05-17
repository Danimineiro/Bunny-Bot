using DataLayer.Components;
using DataLayer.Model;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class RemoveUserBirthday : ISubCommand
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IGuildDataService ServerDataService { get; } = Program.Services.GetRequiredService<IGuildDataService>();
    private IReactionEmoteService ReactionEmoteService { get; } = Program.Services.GetRequiredService<IReactionEmoteService>();
    private IBirthdayService BirthdayService { get; } = Program.Services.GetRequiredService<IBirthdayService>();

    public string CommandName { get; } = "remove_user";
    public string LogNameShort { get; } = "RM_User_BS";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.SaveServerData;
    public ServicePresence AssociatedPresence { get; } = ServicePresence.None;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync();

        if (parms["user"] is not SocketGuildUser user) throw new CommandHandlerException("Couldn't parse the given user.");

        ulong guildId = command.GetGuildId();
        GuildData guildData = ServerDataService.GetGuildData(guildId);
        await BirthdayService.RemoveUserBirthday(guildId, user.Id);

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content = $"Successfully removed the user birthday from the server database! {ReactionEmoteService.RandomEmote(guildId, EmoteType.Happy)}";
        });
        await DiscordClientLogger.Log("A user birthday was removed from the database using a moderator command", source: LogNameShort);
    }
}
