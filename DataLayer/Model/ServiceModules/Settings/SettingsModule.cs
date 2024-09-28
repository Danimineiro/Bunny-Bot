namespace DataLayer.Model.ServiceModules.Settings;

public sealed class SettingsModule
{
    public TimeSpan ServerTimeOffset { get; set; }
    [JsonIgnore]
    public DateTimeOffset ServerDateTimeOffset => DateTimeOffset.UtcNow.Add(ServerTimeOffset);
}
