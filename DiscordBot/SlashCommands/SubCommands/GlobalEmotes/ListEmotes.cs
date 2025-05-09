using DataLayer.Components;
using DataLayer.Model;
using DataLayer.Model.ServiceModules.Emotes;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using System.Text;
using GuildEmote = DataLayer.Model.GuildEmote;

namespace DiscordBot.SlashCommands.SubCommands.GlobalEmotes;

internal sealed class ListEmotes : ISubCommand
{
    private DiscordSocketClient DiscordClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();
    private IGuildDataService ServerDataService { get; } = Program.Services.GetRequiredService<IGuildDataService>();
    private IReactionEmoteService ReactionEmoteService { get; } = Program.Services.GetRequiredService<IReactionEmoteService>();

    private const int DiscordNameLength = 32;

    public string CommandName { get; } = "list";
    public string LogNameShort { get; } = "ListEmotes";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.DoNothing;
    public ServicePresence AssociatedPresence { get; } = ServicePresence.None;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        EmoteType[] emoteTypes = Enum.GetValues<EmoteType>();

        ulong guildId = command.GetGuildId();
        GuildData guildData = ServerDataService.GetGuildData(guildId);
        StringBuilder[] builders = EmoteStringBuilders(guildId, emoteTypes, guildData);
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
                    IconUrl = ReactionEmoteService.RandomEmote(guildId, type).Url,
                },
                Color = Random.Shared.NextDiscordColor(),
                Description = builder.ToString()
            };

            embeds[i] = embed.Build();
        }

        await command.ModifyOriginalResponseAsync(message => message.Embeds = embeds);
    }

    private StringBuilder[] EmoteStringBuilders(ulong guildId, EmoteType[] emoteTypes, GuildData guildData)
    {
        StringBuilder[] builders = new StringBuilder[emoteTypes.Length - 1];

        Span<char> userName = stackalloc char[DiscordNameLength];

        //Skip EmoteType.Invalid
        for (int typeIndex = 1; typeIndex < emoteTypes.Length; typeIndex++)
        {
            EmoteType type = emoteTypes[typeIndex];
            GuildEmote[] emotes = ReactionEmoteService.GetAllOfType(guildId, type);

            int maxNameLength = 0;
            StringBuilder emoteTable = builders[typeIndex - 1] = new();
            for (int emoteIndex = 0; emoteIndex < emotes.Length; emoteIndex++)
            {
                GuildEmote reactionEmote = emotes[emoteIndex];
                Emote emote = Emote.Parse(reactionEmote.EmoteString);
                string user = DiscordClient.GetUser(reactionEmote.Uploader.Id).GlobalName;

                userName.Fill('\u2800');
                user.AsSpan().CopyTo(userName);

                maxNameLength = Math.Max(user.Length, maxNameLength);

                emoteTable.AppendLine($"{emote} Registrant: {userName[..maxNameLength]}.");
            }
        }

        return builders;
    }
}
