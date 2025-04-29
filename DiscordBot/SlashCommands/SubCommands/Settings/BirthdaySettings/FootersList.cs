using DataLayer.Components;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using System.Text;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class FootersList : SettingsBase
{
    private IServerDataService ServerDataService { get; } = Program.Services.GetRequiredService<IServerDataService>();

    public override string CommandName { get; } = "list_footers";

    public override async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        StringBuilder messageBuilder = new("### Footers in pool:\n");
        foreach ((Ulid ulid, string footers) in ServerDataService.GetGuildData(command.GetGuildID()).BirthdayModule.EmbedFooters)
        {
            messageBuilder.AppendLine($"ID: {ulid}, Title: {footers}");
        }

        await command.ModifyOriginalResponseAsync(message => message.Content = messageBuilder.ToString());
    }
}
