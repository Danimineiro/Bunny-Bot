using DataLayer.Components.Json.Converters;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataLayer.Components.Json;

public static class JsonOptions
{
    public static JsonSerializerOptions Options { get; } = new()
    {
        WriteIndented = true,
        Converters =
        {
            new JsonStringEnumConverter(),
            new GuildPermissionConverter(),
            new ApplicationCommandOptionChoicePropertiesConverter()
        }
    };
}
