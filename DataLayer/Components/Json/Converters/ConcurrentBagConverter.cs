using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataLayer.Components.Json.Converters;

internal class ConcurrentBagConverter<T> : JsonConverter<ConcurrentBag<T>> where T : struct
{
    public override ConcurrentBag<T>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (JsonSerializer.Deserialize<IEnumerable<T>>(ref reader, options) is not IEnumerable<T> values) throw new JsonException();

        return new ConcurrentBag<T>(values);
    }

    public override void Write(Utf8JsonWriter writer, ConcurrentBag<T> value, JsonSerializerOptions options)
    {
        T[] values = [.. value];
        JsonSerializer.Serialize(writer, values, options);
    }
}
