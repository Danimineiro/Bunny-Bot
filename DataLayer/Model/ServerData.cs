using DataLayer.Components;
using DataLayer.Model.ServiceModules.Birthdays;
using DataLayer.Model.ServiceModules.Emotes;
using DataLayer.Model.ServiceModules.Images;
using DataLayer.Model.ServiceModules.ReactionRoles;
using DataLayer.Model.ServiceModules.Settings;
using Discord;
using System.Collections.ObjectModel;
using System.Text.Json.Serialization;

namespace DataLayer.Model;

public sealed class ServerData(IDiscordClientLogger logger)
{
    public required ulong ServerID { get; init; }

    public ReactionRoleModule ReactionRoleModule { get; init; } = new();

    public ImageModule ImageModule { get; init; } = new();

    public BirthdayModule BirthdayModule { get; init; } = new();

    public SettingsModule SettingsModule { get; init; } = new();

    public ReactionEmoteModule ReactionEmoteData { get; init; } = new(logger);

    public Emote RandomEmote(EmoteType type) => Emote.Parse(ReactionEmoteData.RandomEmote(type).EmoteString);

    public ReadOnlyCollection<ReactionEmote> GetEmotes(EmoteType type) => ReactionEmoteData.GetAllEmotesForType(type);

    [JsonIgnore]
    public DateTimeOffset ServerDateTimeOffset => SettingsModule.ServerDateTimeOffset;
}
