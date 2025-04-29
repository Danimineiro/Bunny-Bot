using DataLayer.Components;
using DataLayer.Model;
using DataLayer.Model.GlobalData.GlobalUsers;
using DataLayer.Model.ServiceModules.Emotes;
using DataLayer.Model.ServiceModules.ReactionRoles;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using System.Numerics;

namespace DiscordBot.SlashCommands.SubCommands.ReactionRoles;

internal class ClearReactionRoleMessage : ISubCommand
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IServerDataService ServerDataService { get; } = Program.Services.GetRequiredService<IServerDataService>();
    private DiscordSocketClient DiscordClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();

    public string CommandName { get; } = "clear";
    public string LogNameShort { get; } = "ReactRoleClear";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.SaveServerAndTryRemovePresence;
    public ServicePresence AssociatedPresence { get; } = ServicePresence.ReactionModule;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        if (parms["message_id"] is not string message_id || !ulong.TryParse(message_id, out ulong messageID)) throw new CommandHandlerException("The given message_id could not be parsed.");
        if (parms["channel"] is not IGuildChannel channel) throw new CommandHandlerException("The given channel could not be parsed.");
        if (command.GuildId is not ulong guildID) throw new CommandHandlerException("We couldn't detect the id of the Server that you are in.");

        BigInteger messageChannelID = ReactionRoleModule.GetBigInt(channel.Id, messageID);
        await DiscordClientLogger.Log($"A user is trying to clear a reactionRoleMessage with an id of {messageChannelID}", source: LogNameShort);

        ServerData guildData = ServerDataService.GetGuildData(guildID);
        ReactionRoleModule reactionRoleModule = guildData.ReactionRoleModule;
        if (!reactionRoleModule.ReactionRoleMessages.Remove(messageChannelID, out ReactionRoleMessage message)) throw new CommandHandlerException("Could not find a reaction role message to act on with the given Channel and MessageID");

        await DiscordClientLogger.Log($"Cleared a reactionRoleMessage with an id of {messageChannelID}", source: LogNameShort);
        await message.ClearReactions(DiscordClient.GetGuild(guildID), DiscordClientLogger).ConfigureAwait(false);

        await command.ModifyOriginalResponseAsync(message => message.Content = $"Cleared all specified reactions off the message successfully and deregistered the message from the database! {guildData.RandomEmote(EmoteType.Hype)}");
    }
}
