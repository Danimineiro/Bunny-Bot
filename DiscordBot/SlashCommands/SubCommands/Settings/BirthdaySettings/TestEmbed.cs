using DataLayer.Components.Services.Commands;
using DataLayer.Utils;
using Discord;
using Discord.WebSocket;
using DiscordBot.TimedActions;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class TestEmbed(DiscordSocketClient client) : IInjectableCommand<TestEmbed>
{
    public static string CommandName => "settings birthdays test_embed";

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();

        SocketGuildUser user = client.GetGuild(guildId).GetUser(command.User.Id);
        (Embed embed, SocketGuildUser? _) = await BirthdayTasks.CreateBirtdayEmbeds([user], client.GetGuild(guildId)).SingleAsync();

        List<ulong> mentionedUser = [];
        mentionedUser.Add(user.Id);
        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Embed = embed;
            message.AllowedMentions = new(new() { UserIds = mentionedUser });
        });
    }
}
