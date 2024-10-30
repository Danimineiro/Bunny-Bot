using System.Runtime.InteropServices;

namespace DataLayer.Model.ServiceModules.Images;

public sealed class ImageModule
{
    public List<ImageData> RandomImages { get; init; } = [];

    public ImageData GetRandomImage()
    {
        lock (RandomImages)
        {
            Span<ImageData> images = CollectionsMarshal.AsSpan(RandomImages);
            if (images.IsEmpty) return default;

            int randomIndex = Random.Shared.Next(images.Length);
            return images[randomIndex];
        }
    }

    public void AddRandomImage(ImageData newImage)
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
            num = RandomImages.RemoveAll(data => data.Ulid == ulid);
        }

        return num != 0;
    }
}
