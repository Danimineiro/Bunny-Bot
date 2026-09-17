using DataLayer.Model;
using DataLayer.Model.Guilds;
using DataLayer.Model.Guilds.Images;
using DataLayer.Utils;
using Microsoft.EntityFrameworkCore;

namespace DataLayer.Components.Services.Guild;
public class RandomImageService(DiscordDbContext dbContext, IDiscordClientLogger logger, IGlobalUserService userService, IDBDiscordGuildService guildService) : IRandomImageService
{
    private IDBDiscordGuildService GuildService { get; } = guildService;
    private IGlobalUserService UserService { get; } = userService;
    private IDiscordClientLogger Logger { get; } = logger;
    private DiscordDbContext DbContext { get; } = dbContext;

    public async Task<GuildImage?> GetRandomImage(ulong guildId)
    {
        GuildImage[] images = await DbContext.GuildImages.Where(image => image.Guild.Id == guildId).ToArrayAsync();

        if (images.Length == 0) return null;
        
        return images[Random.Shared.Next(images.Length)];
    }

    public async Task AddRandomImage(ulong guildId, ulong uploaderId, string authorUrl, string author, string imageUrl, string title)
    {
        DiscordGuild guild = await GuildService.GetGuild(guildId);
        DiscordUser uploader = await DbContext.GetOrCreateUser(uploaderId);

        GuildImage entity = new(authorUrl, author, imageUrl, title)
        { 
            Guild = guild, 
            Uploader = uploader 
        };

        DbContext.Add(entity);

        await DbContext.SaveChangesAsync();
        await Logger.LogInformation($"User: {uploaderId} successfully added new Image with Id: {entity.Id} to database.", "RandImg");
    }


    public async Task RemoveRandomImage(Ulid ulid)
    {
        if (await DbContext.GuildImages.FindAsync(ulid) is not GuildImage image) throw new KeyNotFoundException($"Couldn't find a GuildImage with an Id of {ulid}.");

        DbContext.GuildImages.Remove(image);
        await DbContext.SaveChangesAsync();

        await Logger.LogInformation($"Successfully removed Image with Id: {ulid} from database.", "RandImg");
    }
}
