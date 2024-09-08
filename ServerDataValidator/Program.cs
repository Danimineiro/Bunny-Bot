using DataLayer.Components.Json;
using DataLayer.Components.Json.Converters;
using DataLayer.Model;
using DataLayer.Model.ServiceModules;
using DataLayer.Model.ServiceModules.Birthdays;
using ServerDataValidator.Update.UpdateModel;
using System.Text.Json;

internal class Program
{
    public static JsonSerializerOptions Options { get; } = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString,
        WriteIndented = true,
        Converters =
        {
            new BirthdayDictionaryConverter<Ulid, Birthday>()
        }
    };

    private async static Task Main()
    {
        await using FileStream stream = File.OpenRead(@"..\..\..\..\ServerData.json");
        ServerData? data = await JsonSerializer.DeserializeAsync<ServerData>(stream, JsonOptions.Options);

        //if (data == null) return;

        //SortedSet<Birthday> Birthdays = new(data.Value.Birthdays.Select(date => Birthday.Create(date.Day, date.Month, date.Users.Select(c => c.UserID).ToList())));

        //BirthdayModule module = new()
        //{
        //    BirthdayChannelID = data.Value.Channel,
        //    Birthdays = Birthdays
        //};

        //await using FileStream outStream = File.Create(@"..\..\..\..\ServerData2.json");
        //await JsonSerializer.SerializeAsync(outStream, data, JsonOptions.Options);
    }
}
