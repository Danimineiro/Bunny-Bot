using System.Collections.Concurrent;
using System.Numerics;

namespace DataLayer.Model.ServiceModules.ReactionRoles;

public sealed class ReactionRoleModule
{
    public ConcurrentDictionary<BigInteger, ReactionRoleMessage> ReactionRoleMessages { get; init; } = [];

    public bool Add(ReactionRoleCreationArgs args, out string reason)
    {
        reason = string.Empty;
        BigInteger reactionRoleMessageID = args.ReactionRoleMessageID;
        if (ReactionRoleMessages.TryGetValue(reactionRoleMessageID, out ReactionRoleMessage reactionRoleMessage))
        {
            if (!reactionRoleMessage.EmojiRoleDic.TryAdd(args.Emoji, args.RoleID)) 
            {
                reason = "The emoji was already present and in use for the message and channel combination.";
                return false; 
            }

            return true;
        }

        if(!ReactionRoleMessages.TryAdd(reactionRoleMessageID, args))
        {
            reason = "You somehow timed adding a reaction message twice at the same time.";
            return false;
        }

        return true;
    }

    public static BigInteger GetBigInt(ulong channelID, ulong messageID) => new BigInteger(channelID) << 64 | new BigInteger(messageID);
}
