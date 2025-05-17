using DataLayer.Components;
using DataLayer.Model;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class FooterAdd : SettingsBase
{
    private IBirthdayService BirthdayService { get; } = Program.Services.GetRequiredService<IBirthdayService>();

    public override string CommandName { get; } = "add_footer";

    public override async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();

        if (parms["footer"] is not string footer) throw new CommandHandlerException("The given footer could not be parsed.");

        await BirthdayService.AddEmbedFormatOption(guildId, GuildBirthdayFormatOptionType.Footer, footer);
        await command.ModifyOriginalResponseAsync(message => message.Content = $"Added the new footer {footer}.");
    }
}
