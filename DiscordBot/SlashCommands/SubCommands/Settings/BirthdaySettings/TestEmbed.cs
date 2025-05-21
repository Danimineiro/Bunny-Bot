using Discord;
using Discord.WebSocket;
using DiscordBot.TimedActions;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class TestEmbed : SettingsBase
{
    private DiscordSocketClient DiscordClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();

    public override string CommandName { get; } = "test_embed";

    public override PostCommandAction PostCommandAction { get; } = PostCommandAction.DoNothing;

    public override async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();

        SocketGuildUser user = DiscordClient.GetGuild(guildId).GetUser(command.User.Id);
        (Embed embed, SocketGuildUser? _) = await BirthdayTasks.CreateBirtdayEmbeds([user], DiscordClient.GetGuild(guildId)).SingleAsync();

        List<ulong> mentionedUser = [];
        mentionedUser.Add(user.Id);
        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Embed = embed;
            message.AllowedMentions = new(new() { UserIds = mentionedUser });
        });
    }
}
