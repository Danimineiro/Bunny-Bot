using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class SetBirthdayChannel : ISubCommand
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IBirthdayService BirthdayService { get; } = Program.Services.GetRequiredService<IBirthdayService>();

    private DiscordSocketClient DiscordClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();

    public string CommandName { get; } = "set_channel";
    public string LogNameShort { get; } = "BD_Set_Channel";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.SaveServerData;
    public ServicePresence AssociatedPresence { get; } = ServicePresence.None;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();

        if (parms["channel"] is not IGuildChannel channel) throw new CommandHandlerException("The channel could not be parsed.");

        SocketGuild guild = DiscordClient.GetGuild(channel.GuildId);
        SocketTextChannel socketTextChannel = guild.GetTextChannel(channel.Id);

        await BirthdayService.ChangeBirthdaySettings(guildId, settings =>
        {
            settings.BirthdayChannelId = channel.Id;
        });

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content = $"Set the birthday channel to {socketTextChannel.Mention}";
        });

        await DiscordClientLogger.Log($"Set the birthday channel for server {guild.Id} to {channel.Id}");
    }
}
