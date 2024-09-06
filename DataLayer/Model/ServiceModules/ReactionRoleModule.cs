namespace DataLayer.Model.ServiceModules;

public record ReactionRoleModule
{
    public List<ReactionRoleMessage> ReactionRoleMessages { get; init; } = [];

    public void Add(ReactionRoleMessage reactionRoleMessage) => ReactionRoleMessages.Add(reactionRoleMessage);
}
