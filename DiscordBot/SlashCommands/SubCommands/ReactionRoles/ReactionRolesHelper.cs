using DataLayer.Components.Services.Commands;
using Discord;

namespace DiscordBot.SlashCommands.SubCommands.ReactionRoles;

internal sealed class ReactionRolesHelper
{
    public static void ErrorIfReactionRolePermissionsUnavailable(GuildPermissions guildPermissions)
    {
        if (!guildPermissions.AddReactions) throw new UserErrorException("The bot requires the permission to add reactions in order to work with reaction roles, because it otherwise can't add reactions.");
        if (!guildPermissions.ManageRoles) throw new UserErrorException("The bot requires the permission to manage roles in order to work with reaction roles, because it otherwise can't add or remove roles from members.");
        if (!guildPermissions.UseExternalEmojis) throw new UserErrorException("The bot requires the permission to use external emojis in order to work with reaction roles, because it otherwise can't use external emojis to react.");
    }
}
