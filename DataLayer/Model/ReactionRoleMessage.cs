namespace DataLayer.Model;

public readonly record struct ReactionRoleMessage()
{
    public required ulong ChannelID { get; init; }

    public required ulong MessageID { get; init; }

    public Dictionary<string, string> EmojiRoleDic { get; init; } = [];
}
