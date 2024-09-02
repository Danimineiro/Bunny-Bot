using System.Text.Json.Serialization;

namespace DataLayer.Model
{
    public readonly record struct Birthday
    {
        public required int Day { get; init; }

        public required int Month { get; init; }

        [JsonIgnore]
        public string Key => $"{Day.ToString().PadLeft(2, '0')}/{Month.ToString().PadLeft(2, '0')}";

        public required DiscordUser DiscordUser { get; init; }
    }
}
