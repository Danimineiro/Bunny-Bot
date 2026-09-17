using DataLayer.Components.Services;
using DataLayer.Components.Services.Birthdays;
using DataLayer.Components.Services.Commands;
using DataLayer.Utils;
using Discord;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class SetBirthdayChannel(DiscordSocketClient client, IDiscordClientLogger logger, IBirthdayService birthdays) : IInjectableCommand<SetBirthdayChannel, IGuildChannel>
{
    private const string LogNameShort = "BD_Set_Channel";
    public static string CommandName => "settings birthdays set_channel";

    async Task IInjectableCommand<SetBirthdayChannel, IGuildChannel>.Run(SocketSlashCommand command, IGuildChannel channel)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();

        SocketGuild guild = client.GetGuild(channel.GuildId);
        SocketTextChannel socketTextChannel = guild.GetTextChannel(channel.Id);

        await birthdays.ChangeBirthdaySettings(guildId, settings =>
        {
            settings.BirthdayChannelId = channel.Id;
        });

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content = $"Set the birthday channel to {socketTextChannel.Mention}";
        });

        await logger.Log($"Set the birthday channel for server {guild.Id} to {channel.Id}");
    }

    IGuildChannel IInjectableCommand<SetBirthdayChannel, IGuildChannel>.ValidateAndUnbox(Dictionary<string, object> parms)
    {
        if (parms["channel"] is not IGuildChannel channel) throw new CommandHandlerException("The channel could not be parsed.");
        if (channel.ChannelType is not ChannelType.Text) throw new UserErrorException($"Please supply a text channel for this command. A {channel.ChannelType} may not be used.");
        return channel;
    }
}
