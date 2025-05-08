using System.Runtime.InteropServices;

namespace DataLayer.Model.ServiceModules.Images;

public sealed class ImageModule
{
    public List<DiscordImage> RandomImages { get; init; } = [];

    public DiscordImage GetRandomImage()
    {
        lock (RandomImages)
        {
            Span<DiscordImage> images = CollectionsMarshal.AsSpan(RandomImages);
            if (images.IsEmpty) return default;

            int randomIndex = Random.Shared.Next(images.Length);
            return images[randomIndex];
        }
    }

    public void AddRandomImage(DiscordImage newImage)
    {
        lock (RandomImages)
        {
            RandomImages.Add(newImage);
        }
    }

    public bool RemoveRandomImage(Ulid ulid)
    {
        int num = 0;

        lock (RandomImages)
        {
            num = RandomImages.RemoveAll(data => data.Id == ulid);
        }

        return num != 0;
    }
}
