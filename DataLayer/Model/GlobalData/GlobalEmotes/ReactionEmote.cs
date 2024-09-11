namespace DataLayer.Model.GlobalData.GlobalEmotes;

public readonly record struct ReactionEmote()
{
    public required ulong EmoteID { get; init; }

    public required string EmoteString { get; init; }

    public required ulong UploaderID { get; init; }

    public DateTime UploadDate { get; init; } = DateTime.UtcNow;

    public static implicit operator ulong(ReactionEmote emote) => emote.EmoteID;
}
