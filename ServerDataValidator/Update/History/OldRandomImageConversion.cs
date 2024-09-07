using DataLayer.Model.ServiceModules.Images;
using ServerDataValidator.Update.UpdateModel;
using System.Text.Json;

namespace ServerDataValidator.Update.History;

[Obsolete]
internal class OldRandomImageConversion
{
    public static JsonSerializerOptions Options { get; } = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString,
        WriteIndented = true
    };

    private async static Task OldMain()
    {
        await using FileStream stream = File.OpenRead(@"..\..\..\..\RandomImageData.json");
        RandomImage[]? data = await JsonSerializer.DeserializeAsync<RandomImage[]>(stream, Options);

        if (data == null) return;
        int dataCount = data.Length;

        ImageData[] newData = new ImageData[dataCount];
        for (int i = 0; i < dataCount; i++)
        {
            RandomImage old = data[i];
            newData[i] = new()
            {
                Author = old.Author,
                AuthorUrl = old.AuthorURL,
                ImageUrl = old.ImgUrl,
                Title = old.Title,
                UserID = old.AddedByID,
                Ulid = Ulid.NewUlid(DateTimeOffset.UtcNow)
            };
        }

        await Console.Out.WriteLineAsync(JsonSerializer.Serialize(newData, Options));
    }
}
