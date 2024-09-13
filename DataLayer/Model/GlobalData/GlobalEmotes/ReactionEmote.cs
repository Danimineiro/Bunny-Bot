namespace DataLayer.Model.GlobalData.GlobalEmotes;

public readonly record struct ReactionEmote()
{
    public required ulong EmoteID { get; init; }

    public required string EmoteString { get; init; }

    public required ulong UploaderID { get; init; }

    public DateTime UploadDate { get; init; } = DateTime.UtcNow;

    public static ReactionEmote Empty { get; } = new() 
    { 
        EmoteID = 1284097310397304875, 
        EmoteString = @"<:BlankFallback:1284097310397304875>", 
        UploaderID = 186728670235197440,
        UploadDate = new(2024, 9, 13, 12, 28, 0) 
    };

    public static implicit operator ulong(ReactionEmote emote) => emote.EmoteID;
}
