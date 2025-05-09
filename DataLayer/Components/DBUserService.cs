using DataLayer.Model;
using DataLayer.Model.GlobalData;
using DataLayer.Model.GlobalData.GlobalUsers;

namespace DataLayer.Components;
public class DBUserService(IDBDiscordGuildService guildService, IDiscordClientLogger logger, DiscordDbContext dbContext) : IGlobalUserService
{
    private IDBDiscordGuildService GuildService { get; } = guildService;
    private IDiscordClientLogger Logger { get; } = logger;
    private DiscordDbContext DbContext { get; } = dbContext;

    public OldDiscordUser[] DiscordUsers => [];

    private async Task<DiscordUser> CreateUser(ulong userId)
    {
        DiscordUser entity = new(userId);
        DbContext.DiscordUsers.Add(entity);
        await DbContext.SaveChangesAsync();

        await Logger.LogInformation($"Added new user with Id: {userId} to Database", "UserService");
        return entity;
    }

    public async Task<DiscordUser> GetOrCreateUser(ulong userId)
    {
        if (DbContext.DiscordUsers.Find(userId) is DiscordUser user) return user;

        return await CreateUser(userId);
    }

    public async Task AddServicePresence(ulong userId, ulong guildId, ServicePresence presence)
    {
        try
        {
            DiscordUser user = await GetOrCreateUser(userId);
            DiscordGuild guild = GuildService.GetGuild(guildId);

            if (user.GetServicePresence(guild) is GuildServicePresence guildServicePresence)
            {
                guildServicePresence.ServicePresence |= presence;
                return;
            }

            DbContext.Add(new GuildServicePresence(presence) { DiscordUser = user, Guild = guild });
        }
        finally
        {
            await DbContext.SaveChangesAsync();
            await Logger.LogInformation($"Added ServicePresence of: {presence} to user with Id: {userId} to Database.", "UserService");
        }
    }

    public async Task RemoveServicePresence(ulong userId, ulong guildId, ServicePresence presence)
    {
        DiscordUser user = await GetOrCreateUser(userId);
        DiscordGuild guild = GuildService.GetGuild(guildId);

        if (user.GetServicePresence(guild) is not GuildServicePresence guildServicePresence)
        {
            await Logger.LogInformation($"Couldn't remove ServicePresence of: {presence} from user with Id: {userId} from Database. No {nameof(GuildServicePresence)} was present.", "UserService");
            return;
        }

        guildServicePresence.ServicePresence &= ~presence;

        await DbContext.SaveChangesAsync();
        await Logger.LogInformation($"Removed ServicePresence of: {presence} from user with Id: {userId} from Database.", "UserService");

        return;
    }

    public async Task AddUploadedEmojiId(ulong userId, ulong emoteId)
    {
        DiscordUser user = await GetOrCreateUser(userId);

        if (DbContext.GuildEmojis.Find(emoteId) is not GuildEmote emote) throw new KeyNotFoundException($"Couldn't find Emote with Id {emoteId} in database.");

        user.UploadedEmotes.Add(emote);
        await DbContext.SaveChangesAsync();
        await Logger.LogInformation($"Added emote: {emoteId} to uploaded emotes of User: {userId}.", "UserService");
    }

    public async Task RemoveUploadedEmojiIDFromUser(ulong userId, ulong emoteId)
    {
        DiscordUser user = await GetOrCreateUser(userId);

        if (DbContext.GuildEmojis.Find(emoteId) is not GuildEmote emote) throw new KeyNotFoundException($"Couldn't find Emote with Id {emoteId} in database.");

        if (!user.UploadedEmotes.Remove(emote))
        {
            await Logger.LogInformation($"Couldn't remove {emoteId} from uploaded emotes of User: {userId}, because it wasn't present there.", "UserService");
            return;
        }

        await DbContext.SaveChangesAsync();
        await Logger.LogInformation($"Removed {emoteId} from uploaded emotes of User: {userId}.", "UserService");
    }

    public async Task UpdateUserLastSeen(ulong userId)
    {
        DiscordUser user = await GetOrCreateUser(userId);
        user.LastSeen = DateTime.UtcNow;
        await DbContext.SaveChangesAsync();
    }
}
