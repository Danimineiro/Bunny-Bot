using DiscordBot.SlashCommands.SubCommands.ReactionRoleCommands;

namespace DiscordBot.SlashCommands.SubCommands.ReactionRoles;

internal sealed class ReactionRolesRouter : SubCommandRouter
{
    public override string LogNameShort { get; } = "ReactRoleRtr";

    protected override string TopLevelCommandName { get; } = "reaction_roles";

    protected override ISubCommandHandler[] SubCommands { get; } =
    [
        new AddReactionRole(),
        new ListReactionRoleMessages(),
        new RemoveReactionRole(),
        new ClearReactionRoleMessage()
    ];
}
