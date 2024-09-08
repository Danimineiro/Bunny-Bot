using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace DataLayer.Components.Json.Converters
{
    internal class ConcurrentDictionaryConverter<TValue> : JsonConverter<ConcurrentDictionary<BigInteger, TValue>> where TValue : struct
    {
        public override ConcurrentDictionary<BigInteger, TValue>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            ConcurrentDictionary<BigInteger, TValue> dictionary = [];

            if (reader.TokenType != JsonTokenType.StartObject) throw new JsonException();

            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject) break;

                if (reader.TokenType != JsonTokenType.PropertyName) throw new JsonException();
                if (!BigInteger.TryParse(reader.GetString(), out BigInteger key)) throw new JsonException();

                reader.Read();

                TValue value = JsonSerializer.Deserialize<TValue>(ref reader, options);

                dictionary[key] = value;
            }

            return dictionary;
        }

        public override void Write(Utf8JsonWriter writer, ConcurrentDictionary<BigInteger, TValue> value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();

            BigInteger[] keys = [.. value.Keys];
            for (int i = 0; i < keys.Length; i++)
            {
                writer.WritePropertyName(keys[i].ToString());
                JsonSerializer.Serialize(writer, value[keys[i]], options);
            }

            writer.WriteEndObject();
        }
    }
}
