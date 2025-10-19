using Discord;

namespace DiscordBot.SlashCommands.SubCommands.ReactionRoles;

internal sealed class ReactionRolesRouter : SubCommandRouter, ICommandHandler
{
    public override string LogNameShort { get; } = "ReactRoleRtr";

    protected override string CommandName { get; } = "reaction_roles";

    protected override ISubCommand[] SubCommands { get; } =
    [
        new AddReactionRoleMessage(),
        new ListReactionRoleMessages(),
        new RemoveReactionRoleMessage(),
        new ClearReactionRoleMessage()
    ];

    public static void ErrorIfReactionRolePermissionsUnavailable(GuildPermissions guildPermissions)
    {
        if (!guildPermissions.AddReactions) throw new CommandHandlerException("The bot requires the permission to add reactions in order to work with reaction roles, because it otherwise can't add reactions.");
        if (!guildPermissions.ManageRoles) throw new CommandHandlerException("The bot requires the permission to manage roles in order to work with reaction roles, because it otherwise can't add or remove roles from members.");
        if (!guildPermissions.UseExternalEmojis) throw new CommandHandlerException("The bot requires the permission to use external emojis in order to work with reaction roles, because it otherwise can't use external emojis to react.");
    }
}
