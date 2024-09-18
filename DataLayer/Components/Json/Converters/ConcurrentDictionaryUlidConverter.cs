using Discord;
using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataLayer.Components.Json.Converters;

internal class ConcurrentDictionaryUlidConverter<T> : JsonConverter<ConcurrentDictionary<Ulid, T>>
{
    public override ConcurrentDictionary<Ulid, T>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        ConcurrentDictionary<Ulid, T> dictionary = [];

        if (reader.TokenType != JsonTokenType.StartObject) throw new JsonException();

        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject) break;

            if (reader.TokenType != JsonTokenType.PropertyName) throw new JsonException();
            if (!Ulid.TryParse(reader.GetString(), out Ulid key)) throw new JsonException();
            reader.Read();
            if (JsonSerializer.Deserialize<T>(ref reader, options) is not T value) throw new JsonException();

            dictionary[key] = value;
        }

        return dictionary;
    }

    public override void Write(Utf8JsonWriter writer, ConcurrentDictionary<Ulid, T> value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();

        Ulid[] keys = [.. value.Keys];
        for (int i = 0; i < keys.Length; i++)
        {
            writer.WritePropertyName(keys[i].ToString());
            JsonSerializer.Serialize(writer, value[keys[i]], options);
        }

        writer.WriteEndObject();
    }
}
