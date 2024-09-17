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
}
