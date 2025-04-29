using DataLayer.Components;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using System.Text;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class TitlesList : SettingsBase
{
    private IServerDataService ServerDataService { get; } = Program.Services.GetRequiredService<IServerDataService>();

    public override string CommandName { get; } = "list_titles";

    public override async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        StringBuilder messageBuilder = new("### Titles in pool:\n");
        foreach ((Ulid ulid, string title) in ServerDataService.GetGuildData(command.GetGuildID()).BirthdayModule.EmbedTitles)
        {
            messageBuilder.AppendLine($"ID: {ulid}, Title: {title}");
        }

        await command.ModifyOriginalResponseAsync(message => message.Content = messageBuilder.ToString());
    }
}
