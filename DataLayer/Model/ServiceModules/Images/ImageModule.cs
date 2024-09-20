namespace DataLayer.Model.ServiceModules.Images;

public sealed class ImageModule
{
    public List<ImageData> RandomImages { get; init; } = [];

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
