using System.Numerics;

namespace DataLayer.Model.ServiceModules.ReactionRoles;

public readonly struct ReactionRoleCreationArgs
{
    public required ulong ChannelID { get; init; }

    public required ulong MessageID { get; init; }

    public required ulong RoleID { get; init; }

    public BigInteger ReactionRoleMessageID => ReactionRoleModule.GetBigInt(ChannelID, MessageID);

    public required string Emoji { get; init; }

    public static implicit operator ReactionRoleMessage(ReactionRoleCreationArgs args)
    {
        ReactionRoleMessage reactionRoleMessage = new() { ChannelID = args.ChannelID, MessageID = args.MessageID };
        reactionRoleMessage.EmojiRoleDic[args.Emoji] = args.RoleID;
        return reactionRoleMessage;
    }
}
