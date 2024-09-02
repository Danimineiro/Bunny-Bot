namespace DataLayer.Model;

public readonly record struct ReactionRoleMessage()
{
    public required long ChannelID { get; init; }

    public required long MessageID { get; init; }

    public Dictionary<string, string> EmojiRoleDic { get; init; } = [];
}
