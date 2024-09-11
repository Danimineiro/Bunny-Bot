using System.Text.Json.Serialization;

namespace DataLayer.Model.ServiceModules.Birthdays;

public readonly record struct Birthday : IComparable<Birthday>
{
    [JsonInclude]
    public Ulid Ulid { get; private init; }

    [JsonIgnore]
    public int Day => Ulid.Time.Day;
    
    [JsonIgnore]
    public int Month => Ulid.Time.Month;

    public required HashSet<ulong> UserIDs { get; init; }

    public static Birthday Create(int month, int day, params ulong[] userIDs)
    {
        return new()
        {
            Ulid = Ulid.NewUlid(new DateTimeOffset(2000, month, day, 0, 0, 0, TimeSpan.Zero)),
            UserIDs = [.. userIDs]
        };
    }

    public int CompareTo(Birthday other)
    {
        return Ulid.Time.CompareTo(other.Ulid.Time);
    }
}
