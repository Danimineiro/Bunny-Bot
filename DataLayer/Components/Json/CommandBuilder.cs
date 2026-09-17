using DataLayer.Components.Services;
using Discord;
using System.Reflection;
using System.Text.Json;

namespace DataLayer.Components.Json;

public static class CommandBuilder
{
    public async static IAsyncEnumerable<SlashCommandBuilder?> SlashCommandBuilders(string[] files, Assembly assembly, IDiscordClientLogger logger)
    {
        await logger.Log("Deserializing slash commands", logSeverity: LogSeverity.Info, source: "CMDJson");

        for (int i = 0; i < files.Length; i++)
        {
            if (assembly.GetManifestResourceStream(files[i]) is not Stream str) continue;

            using Stream stream = str;
            yield return await JsonSerializer.DeserializeAsync<SlashCommandBuilder>(stream, JsonOptions.Options);
        }
    }
}
