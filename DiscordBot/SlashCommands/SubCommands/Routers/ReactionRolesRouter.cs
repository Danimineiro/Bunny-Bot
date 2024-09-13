namespace DiscordBot.SlashCommands.SubCommands.Routers;

internal sealed class ReactionRolesRouter : SubCommandRouter
{
    public override string LogNameShort { get; } = "ReactRoleRtr";

    protected override string TopLevelCommandName { get; } = "reaction_roles";

    protected override ISubCommandHandler[] SubCommands { get; } =
    [
        new AddReactionRole(),
        new ListReactionRoles(),
        new RemoveReactionRole(),
        new ClearReactionRoleMessage()
    ];
}
