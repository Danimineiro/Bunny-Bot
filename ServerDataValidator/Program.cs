using DataLayer.Components;
using DataLayer.Model;
using System.Text.Json;

internal class Program
{
    private async static Task Main()
    {
        await using FileStream stream = File.OpenRead(@"C:\Users\Dani\Documents\GitHub\DiscordBot\ServerData.json");
        ServerData data = await JsonSerializer.DeserializeAsync<ServerData>(stream, JsonOptions.Options);

        
        await Console.Out.WriteLineAsync(JsonSerializer.Serialize(data, JsonOptions.Options));
    }
}