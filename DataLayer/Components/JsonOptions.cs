using DataLayer.Components.Converters;
using Discord;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace DataLayer.Components
{
    public static class JsonOptions
    {
        public static JsonSerializerOptions Options { get; } = new()
        {
            WriteIndented = true,
            Converters =
            {
                new JsonStringEnumConverter(),
                new GuildPermissionConverter()
            }
        };
    }
}
