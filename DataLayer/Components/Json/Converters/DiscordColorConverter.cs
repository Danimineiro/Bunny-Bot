using Discord;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataLayer.Components.Json.Converters;

internal class DiscordColorConverter : JsonConverter<Color>
{
    public override Color Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return new Color(reader.GetUInt32());
    }

    public override void Write(Utf8JsonWriter writer, Color value, JsonSerializerOptions options)
    {
        writer.WriteNumberValue(value.RawValue);
    }
}
