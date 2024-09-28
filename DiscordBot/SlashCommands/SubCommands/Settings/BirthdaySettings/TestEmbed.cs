using DataLayer.Components;
using DataLayer.Model.ServiceModules.Birthdays;
using Discord;
using Discord.WebSocket;
using DiscordBot.TimedActions;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class TestEmbed : SettingsBase
{
    public override string CommandName { get; } = "test_embed";

    public override PostCommandAction PostCommandAction { get; } = PostCommandAction.DoNothing;

    public override async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        BirthdayModule birthdayModule = ActiveData.GetGuildData(command.GetGuildID()).BirthdayModule;

        Embed[] birthdayEmbeds = await BirthdayTasks.CreateBirtdayEmbeds(birthdayModule, Birthday.Create(1, 1, command.User.Id), DiscordClient.GetSocketGuild(command.GetGuildID()));

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Embeds = birthdayEmbeds;
        });
    }
}
