namespace DataLayer.Model;

internal readonly record struct Server()
{
    public required List<ReactionRoleMessage> ReactionRoleMessages { get; init; } = [];

    public required List<ImageData> RandomImages { get; init; } = [];

    public required BirthdayData BirthdayData { get; init; } = new();
}

/* [
**   { 
**     ReactionRoleMessages: [
**       {
**         ChannelID: 969385365565734983,
**         MessageID: 1065806448312979506,
**         EmojiRoleDic: [
**           "string": "string"
**         ]
**       }
**     ],
**     RandomImages: [
**       ...
**     ],
**     BirthdayData: {
**       ...
**     }
**   }
** ]
*/
