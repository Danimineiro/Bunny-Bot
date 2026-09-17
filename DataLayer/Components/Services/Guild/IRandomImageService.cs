using DataLayer.Model.Guilds.Images;

namespace DataLayer.Components.Services.Guild;

public interface IRandomImageService
{
    public Task<GuildImage?> GetRandomImage(ulong guildId);

    public Task AddRandomImage(ulong guildId, ulong uploaderId, string authorUrl, string author, string imageUrl, string title);

    public Task RemoveRandomImage(Ulid ulid);
}
