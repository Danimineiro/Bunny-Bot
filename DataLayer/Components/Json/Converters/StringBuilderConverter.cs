using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataLayer.Components.Json.Converters;

internal class StringBuilderConverter : JsonConverter<StringBuilder>
{
    public override StringBuilder Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.GetString() is not string str) throw new JsonException();
        return new(str);
    }

    public override void Write(Utf8JsonWriter writer, StringBuilder value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}
