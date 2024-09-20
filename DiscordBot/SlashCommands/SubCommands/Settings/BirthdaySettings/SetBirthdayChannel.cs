using DataLayer.Components;
using DataLayer.Model.GlobalData.GlobalUsers;
using Discord;
using Discord.WebSocket;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdayEmbed;

internal class SetBirthdayChannel : ISubCommand
{
    public string CommandName { get; } = "set_channel";

    public string LogNameShort { get; } = "BD_Set_Channel";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.SaveServerData;

    public ServicePresence AssociatedPresence { get; } = ServicePresence.None;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        if (parms["channel"] is not IGuildChannel channel) throw new CommandHandlerException("The channel could not be parsed.");

        SocketGuild guild = DiscordClient.GetGuild(channel.GuildId);
        SocketTextChannel socketTextChannel = guild.GetTextChannel(channel.Id);
        ActiveData.GetGuildData(channel.GuildId).BirthdayModule.BirthdayChannelID = channel.Id;

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content = $"Set the birthday channel to {socketTextChannel.Mention}";
        });

        await Logger.Log($"Set the birthday channel for server {guild.Id} to {channel.Id}");
    }
}
