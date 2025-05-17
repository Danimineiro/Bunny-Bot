using DataLayer.Components;
using DataLayer.Model;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class TitleAdd : SettingsBase
{
    private IBirthdayService BirthdayService { get; } = Program.Services.GetRequiredService<IBirthdayService>();

    public override string CommandName { get; } = "add_title";

    public override async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();

        if (parms["title"] is not string title) throw new CommandHandlerException("The given title could not be parsed.");

        await BirthdayService.AddEmbedFormatOption(guildId, GuildBirthdayFormatOptionType.Title, title);

        await command.ModifyOriginalResponseAsync(message => message.Content = $"Added the new title {title}.");
    }
}
