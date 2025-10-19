using DataLayer;
using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Threading.Channels;

namespace DiscordBot.SlashCommands.SubCommands.ReactionRoles;

internal class ClearReactionRoleMessage : ISubCommand
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IReactionEmoteService ReactionEmoteService { get; } = Program.Services.GetRequiredService<IReactionEmoteService>();
    private IReactionRoleService ReactionRoleService { get; } = Program.Services.GetRequiredService<IReactionRoleService>();
    private DiscordSocketClient DiscordClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();

    public string CommandName { get; } = "clear";
    public string LogNameShort { get; } = "ReactRoleClear";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.SaveServerAndTryRemovePresence;
    public ServicePresence AssociatedPresence { get; } = ServicePresence.ReactionModule;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        if (parms["message_id"] is not string message_id || !ulong.TryParse(message_id, out ulong messageId)) throw new CommandHandlerException("The given message_id could not be parsed.");
        if (parms["channel"] is not IGuildChannel channel) throw new CommandHandlerException("The given channel could not be parsed.");

        ulong guildId = command.GetGuildId();

        SocketGuild guild = DiscordClient.GetGuild(guildId);
        GuildPermissions guildPermissions = guild.GetUser(DiscordClient.CurrentUser.Id).GuildPermissions;
        ReactionRolesRouter.ErrorIfReactionRolePermissionsUnavailable(guildPermissions);
        await DiscordClientLogger.Log($"A user is trying to clear a reactionRoleMessage on a message with Id: {messageId}", source: LogNameShort);

        await ReactionRoleService.RemoveReactionRoleMessage(guildId, channel.Id, messageId);
        await DiscordClientLogger.Log($"Cleared a reactionRoleMessage on a message with Id: {messageId}", source: LogNameShort);
        
        string content = $"Changes to reactions will no longer be tracked on the specified message. {ReactionEmoteService.RandomEmote(guildId, EmoteType.Happy)}";
        if (!guild.CurrentUser.GetPermissions(guild.GetChannel(channel.Id)).Has(ChannelPermission.ManageMessages))
        {
            content += $"\nPlease remove reactions manually as the bot does not have the permission to manage messages in {channel.GetChannelMention()}.";
        }

        await command.ModifyOriginalResponseAsync(message => message.Content = content);
    }
}
