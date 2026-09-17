using DataLayer.Components.Services.Commands;
using DataLayer.Components.Services.Guild;
using DataLayer.Model.Guilds.Emotes;
using DataLayer.Utils;
using Discord;
using Discord.WebSocket;
using System.Text;
using GuildEmote = DataLayer.Model.Guilds.Emotes.GuildEmote;

namespace DiscordBot.SlashCommands.SubCommands.GlobalEmotes;

internal sealed class ListEmotes(DiscordSocketClient client, IReactionEmoteService reactions) : IInjectableCommand<ListEmotes>
{
    private const int DiscordNameLength = 32;
    private const string LogNameShort = "ListEmotes";
    public static string CommandName => "emotes list";

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        EmoteType[] emoteTypes = Enum.GetValues<EmoteType>();

        ulong guildId = command.GetGuildId();
        StringBuilder[] builders = EmoteStringBuilders(guildId, emoteTypes);
        Embed[] embeds = new Embed[builders.Length];

        for (int i = 0; i < builders.Length; i++)
        {
            EmoteType type = emoteTypes[i + 1];
            StringBuilder builder = builders[i];
            EmbedBuilder embed = new()
            {
                Author = new()
                {
                    Name = $"Random {type} emotes:",
                    IconUrl = reactions.RandomEmote(guildId, type).Url,
                },
                Color = Random.Shared.NextDiscordColor(),
                Description = builder.ToString()
            };

            embeds[i] = embed.Build();
        }

        await command.ModifyOriginalResponseAsync(message => message.Embeds = embeds);
    }

    private StringBuilder[] EmoteStringBuilders(ulong guildId, EmoteType[] emoteTypes)
    {
        StringBuilder[] builders = new StringBuilder[emoteTypes.Length - 1];

        Span<char> userName = stackalloc char[DiscordNameLength];

        //Skip EmoteType.Invalid
        for (int typeIndex = 1; typeIndex < emoteTypes.Length; typeIndex++)
        {
            EmoteType type = emoteTypes[typeIndex];
            GuildEmote[] emotes = reactions.GetAllOfType(guildId, type);

            int maxNameLength = 0;
            StringBuilder emoteTable = builders[typeIndex - 1] = new();
            for (int emoteIndex = 0; emoteIndex < emotes.Length; emoteIndex++)
            {
                GuildEmote reactionEmote = emotes[emoteIndex];
                Emote emote = Emote.Parse(reactionEmote.EmoteString);
                string user = client.GetUser(reactionEmote.Uploader.Id).GlobalName;

                userName.Fill('\u2800');
                user.AsSpan().CopyTo(userName);

                maxNameLength = Math.Max(user.Length, maxNameLength);

                emoteTable.AppendLine($"{emote} Registrant: {userName[..maxNameLength]}.");
            }
        }

        return builders;
    }
}
