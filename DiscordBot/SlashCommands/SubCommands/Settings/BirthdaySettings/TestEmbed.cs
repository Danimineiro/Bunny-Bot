using DataLayer.Components;
using DataLayer.Model.ServiceModules.Birthdays;
using Discord;
using Discord.WebSocket;
using DiscordBot.TimedActions;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class TestEmbed : SettingsBase
{
    private DiscordSocketClient DiscordClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();
    private IServerDataService ServerDataService { get; } = Program.Services.GetRequiredService<IServerDataService>();

    public override string CommandName { get; } = "test_embed";

    public override PostCommandAction PostCommandAction { get; } = PostCommandAction.DoNothing;

    public override async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        BirthdayModule birthdayModule = ServerDataService.GetGuildData(command.GetGuildID()).BirthdayModule;

        Embed[] birthdayEmbeds = await BirthdayTasks.CreateBirtdayEmbeds(birthdayModule, Birthday.Create(1, 1, command.User.Id), DiscordClient.GetGuild(command.GetGuildID()));

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Embeds = birthdayEmbeds;
        });
    }
}
