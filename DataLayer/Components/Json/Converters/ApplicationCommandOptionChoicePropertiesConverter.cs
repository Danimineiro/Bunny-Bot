using Discord;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace DataLayer.Components.Json.Converters
{
    internal class ApplicationCommandOptionChoicePropertiesConverter : JsonConverter<ApplicationCommandOptionChoiceProperties>
    {
        public override ApplicationCommandOptionChoiceProperties? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.StartObject) throw new JsonException();

            reader.Read();

            if (reader.TokenType != JsonTokenType.PropertyName) throw new JsonException();

            if (reader.GetString() is not string PropertyName) throw new JsonException();
            if (PropertyName != "Name") throw new JsonException();

            reader.Read();

            if (reader.GetString() is not string Name) throw new JsonException();
                
            reader.Read();
                
            if (reader.TokenType != JsonTokenType.PropertyName) throw new JsonException();

            if (reader.GetString() is not string propName2) throw new JsonException();
            if (PropertyName != "Name") throw new JsonException();

            reader.Read();

            if (reader.GetString() is not string Value) throw new JsonException();

            reader.Read();

            return new ApplicationCommandOptionChoiceProperties() { Name = Name, Value = Value };
        }

        public override void Write(Utf8JsonWriter writer, ApplicationCommandOptionChoiceProperties value, JsonSerializerOptions options)
        {
            throw new NotImplementedException();
        }
    }
}
