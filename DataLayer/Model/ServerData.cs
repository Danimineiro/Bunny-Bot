using DataLayer.Model.ServiceModules;
using Discord;

namespace DataLayer.Model;

public readonly record struct ServerData
{
    public required long ServerID { get; init; }

    public required ReactionRoleModule ReactionRoles { get; init; } = new();

    public required ImageModule Images { get; init; } = new();

    public required BirthdayModule Birthdays { get; init; } = new();

    public ServerData(long serverID) => ServerID = serverID;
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
