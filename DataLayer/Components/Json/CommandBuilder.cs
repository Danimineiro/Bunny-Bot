using DataLayer.Components;
using Discord;
using Discord.Net;
using Discord.WebSocket;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Resources;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace DataLayer.Components.Json
{
    public static class CommandBuilder
    {
        public async static IAsyncEnumerable<SlashCommandBuilder?> SlashCommandBuilders(string[] files, Assembly assembly)
        {
            await Logger.Log("Deserializing slash commands", logSeverity: LogSeverity.Info, source: "CMDJson");

            for (int i = 0; i < files.Length; i++)
            {
                if (assembly.GetManifestResourceStream(files[i]) is not Stream str) continue;

                using Stream stream = str;
                yield return await JsonSerializer.DeserializeAsync<SlashCommandBuilder>(stream, JsonOptions.Options);
            }
        }
    }
}
