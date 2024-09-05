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
    internal class GuildPermissionConverter : JsonConverter<GuildPermission?>
    {
        public override GuildPermission? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            GuildPermission tResult = 0L;
            if (reader.GetString() is not string str) throw new JsonException();

            string[] strings = str.Split(',');
            foreach (ReadOnlySpan<char> enumString in strings)
            {
                tResult |= Enum.Parse<GuildPermission>(enumString);
            }

            return tResult;
        }

        public override void Write(Utf8JsonWriter writer, GuildPermission? value, JsonSerializerOptions options)
        {
            throw new NotImplementedException();
        }
    }
}
