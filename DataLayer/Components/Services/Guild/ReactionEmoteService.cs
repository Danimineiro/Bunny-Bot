using DataLayer.Model;
using DataLayer.Model.Guilds;
using DataLayer.Model.Guilds.Emotes;
using DataLayer.Utils;
using Discord;
using GuildEmote = DataLayer.Model.Guilds.Emotes.GuildEmote;

namespace DataLayer.Components.Services.Guild;

public class ReactionEmoteService(DiscordDbContext dbContext, IDiscordClientLogger logger, IDBDiscordGuildService guildService) : IReactionEmoteService
{
    private IDiscordClientLogger Logger { get; } = logger;
    private IDBDiscordGuildService GuildService { get; } = guildService;
    private DiscordDbContext DbContext { get; } = dbContext;

    private const string FallbackEmote = @"<:BlankFallback:1284097310397304875>";

    public Emote RandomEmote(ulong guildId, EmoteType type)
    {
        GuildEmote[] guildEmotes = GetAllOfType(guildId, type);
        if (guildEmotes.Length == 0) return Emote.Parse(FallbackEmote);

        return Emote.Parse(guildEmotes[Random.Shared.Next(guildEmotes.Length)].EmoteString);
    }

    public GuildEmote[] GetAllOfType(ulong guildId, EmoteType type)
    {
        return [.. DbContext.GuildEmojis.AsEnumerable().Where(emote => emote.Guild.Id == guildId && emote.IsEmoteType(type))];
    }

    public bool IsEmotePresent(ulong guildId, ulong emoteId, EmoteType type)
    {
        return DbContext.GuildEmojis.AsEnumerable().Any(emote => emote.EmoteId == emoteId && emote.IsEmoteType(type));
    }

    public async Task AddEmoteToGuild(ulong guildId, ulong uploaderId, ulong emoteId, EmoteType type, string emoteString)
    {
        DiscordGuild guild = await GuildService.GetGuild(guildId);
        DiscordUser uploader = await DbContext.GetOrCreateUser(uploaderId);

        DbContext.Add(new GuildEmote(emoteId, type, emoteString) { Guild = guild, Uploader = uploader });
        await DbContext.SaveChangesAsync();

        await Logger.LogInformation($"Added new emote with id: {emoteId} to guild with id: {guildId} by uploader with Id: {uploaderId}.", "Reactions");
    }
}
