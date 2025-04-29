using DataLayer.Components;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using System.Text;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class DescriptionsList : SettingsBase
{
    private IServerDataService ServerDataService { get; } = Program.Services.GetRequiredService<IServerDataService>();

    public override string CommandName { get; } = "list_descriptions";

    public override async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        StringBuilder messageBuilder = new("### Descriptions in pool:\n");
        foreach ((Ulid ulid, string descriptions) in ServerDataService.GetGuildData(command.GetGuildID()).BirthdayModule.EmbedDescriptions)
        {
            messageBuilder.AppendLine($"ID: {ulid}, Title: {descriptions}");
        }

        await command.ModifyOriginalResponseAsync(message => message.Content = messageBuilder.ToString());
    }
}
