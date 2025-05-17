using DataLayer.Components;
using DataLayer.Model;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class DescriptionAdd : SettingsBase
{
    private IBirthdayService BirthdayService { get; } = Program.Services.GetRequiredService<IBirthdayService>();

    public override string CommandName { get; } = "add_description";

    public async override Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();

        if (parms["description"] is not string description) throw new CommandHandlerException("The given description could not be parsed.");

        await BirthdayService.AddEmbedFormatOption(guildId, GuildBirthdayFormatOptionType.Description, description);
        await command.ModifyOriginalResponseAsync(message => message.Content = $"Added the new description '{description}'.");
    }
}
