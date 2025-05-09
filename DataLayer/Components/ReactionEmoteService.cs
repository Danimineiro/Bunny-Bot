using DataLayer.Model;
using DataLayer.Model.GlobalData;
using DataLayer.Model.ServiceModules.Emotes;
using Discord;

namespace DataLayer.Components;
public class ReactionEmoteService(DiscordDbContext dbContext, IDiscordClientLogger logger, IDBDiscordGuildService guildService, IGlobalUserService globalUserService) : IReactionEmoteService
{
    private IDiscordClientLogger Logger { get; } = logger;
    private IDBDiscordGuildService GuildService { get; } = guildService;
    private IGlobalUserService GlobalUserService { get; } = globalUserService;
    private DiscordDbContext DbContext { get; } = dbContext;

    private const string FallbackEmote = @"<:BlankFallback:1284097310397304875>";

    public Emote RandomEmote(ulong guildId, EmoteType type)
    {
        Model.GuildEmote[] guildEmotes = GetAllOfType(guildId, type);
        if (guildEmotes.Length == 0) return Emote.Parse(FallbackEmote);

        return Emote.Parse(guildEmotes[Random.Shared.Next(guildEmotes.Length)].EmoteString);
    }

    public Model.GuildEmote[] GetAllOfType(ulong guildId, EmoteType type)
    {
        DiscordGuild guild = GuildService.GetGuild(guildId);
        return [.. guild.GuildEmotes.Where(emote => emote.IsEmoteType(type))];
    }

    public bool IsEmotePresent(ulong guildId, ulong emoteId, EmoteType type)
    {
        DiscordGuild guild = GuildService.GetGuild(guildId);
        return guild.GuildEmotes.Any(emote => emote.EmoteId == emoteId && emote.IsEmoteType(type));
    }

    public async Task AddEmoteToGuild(ulong guildId, ulong uploaderId, ulong emoteId, EmoteType type, string emoteString)
    {
        DiscordGuild guild = GuildService.GetGuild(guildId);
        DiscordUser uploader = await GlobalUserService.GetOrCreateUser(uploaderId);

        DbContext.Add(new Model.GuildEmote(emoteId, type, emoteString) { Guild = guild, Uploader = uploader });
        await DbContext.SaveChangesAsync();

        await Logger.LogInformation($"Added new emote with id: {emoteId} to guild with id: {guildId} by uploader with Id: {uploaderId}.", "Reactions");
    }
}
