using DataLayer.Components;
using DataLayer.Model;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using System.Text;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class FootersList : SettingsBase
{
    private IBirthdayService BirthdayService { get; } = Program.Services.GetRequiredService<IBirthdayService>();

    public override string CommandName { get; } = "list_footers";

    public override async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();

        StringBuilder messageBuilder = new("### Footers in pool:\n");
        foreach (GuildBirthdayFormatOption option in BirthdayService.GetAllGuildBirthdayFormatOptions(guildId, GuildBirthdayFormatOptionType.Description))
        {
            messageBuilder.AppendLine($"Id: {option.Id}, Footer: {option.FormatString}");
        }

        await command.ModifyOriginalResponseAsync(message => message.Content = messageBuilder.ToString());
    }
}
