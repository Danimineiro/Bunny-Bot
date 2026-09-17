using DataLayer.Components.Services.Commands;
using DataLayer.Utils;
using Discord;
using Discord.WebSocket;

namespace DataLayer.Utils;

public static class InteractionHelper
{
    extension(IDiscordInteraction interaction)
    {
        public ulong GetGuildId()
        {
            if (interaction.GuildId == null) throw new CommandHandlerException("The server id of the server you are in could not be found");
            return interaction.GuildId.Value;
        }

        public async Task RespondWithError(string message, IEmote? emote = null)
        {
            ComponentBuilderV2 builder = CreateFailureMessageComponentBuilder(message, emote);
            await interaction.OverwriteOrSendResponse(builder);
        }

        public async Task RespondWithSuccess(string message, IEmote? emote = null)
        {
            ComponentBuilderV2 builder = CreateSuccessMessageComponentBuilder(message, emote);
            await interaction.OverwriteOrSendResponse(builder);
        }

        public async Task OverwriteOrSendResponse(ComponentBuilderV2 builder)
        {
            if (interaction.HasResponded)
            {
                await interaction.ModifyOriginalResponseAsync(message =>
                {
                    message.Flags = MessageFlags.ComponentsV2 | MessageFlags.Ephemeral;
                    message.Components = builder.Build();
                    message.Content = null;
                });
                return;
            }

            await interaction.RespondAsync(components: builder.Build(), ephemeral: true);
        }
    }

    public static ComponentBuilderV2 CreateSuccessMessageComponentBuilder(string title, string message, IEmote? emote = null, TitleSize titleSize = TitleSize.Small) => new ComponentBuilderV2()
        .WithContainer(builder =>
        {
            string titleFormat = titleSize switch
            {
                TitleSize.Default => string.Empty,
                TitleSize.Small => "###",
                TitleSize.Medium => "##",
                TitleSize.Big => "#",
                TitleSize.Mini => "-#",
                TitleSize missing => throw new NotImplementedException($"No format is defined for {nameof(TitleSize)} with value: {{{missing}}}.")
            };

            string emoteString = emote?.ToString() ?? string.Empty;

            builder.WithAccentColor(Color.Green)
                .WithTextDisplay($"{titleFormat} {title}\n{message} {emoteString}");
        });

    public static ComponentBuilderV2 CreateWarningMessageComponentBuilder(string title, string message, IEmote? emote = null, TitleSize titleSize = TitleSize.Small) => new ComponentBuilderV2()
        .WithContainer(builder =>
        {
            string titleFormat = titleSize switch
            {
                TitleSize.Default => string.Empty,
                TitleSize.Small => "###",
                TitleSize.Medium => "##",
                TitleSize.Big => "#",
                TitleSize.Mini => "-#",
                TitleSize missing => throw new NotImplementedException($"No format is defined for {nameof(TitleSize)} with value: {{{missing}}}.")
            };

            string emoteString = emote?.ToString() ?? string.Empty;

            builder.WithAccentColor(Color.Orange)
                .WithTextDisplay($"{titleFormat} {title}\n{message} {emoteString}");
        });

    public static ComponentBuilderV2 CreateFailureMessageComponentBuilder(string title, string message, IEmote? emote = null, TitleSize titleSize = TitleSize.Small) => new ComponentBuilderV2()
        .WithContainer(builder =>
        {
            string titleFormat = titleSize switch
            {
                TitleSize.Default => string.Empty,
                TitleSize.Small => "###",
                TitleSize.Medium => "##",
                TitleSize.Big => "#",
                TitleSize.Mini => "-#",
                TitleSize missing => throw new NotImplementedException($"No format is defined for {nameof(TitleSize)} with value: {{{missing}}}.")
            };

            string emoteString = emote?.ToString() ?? string.Empty;

            builder.WithAccentColor(Color.Red)
                .WithTextDisplay($"{titleFormat} {title}\n{message} {emoteString}");
        });

    public static ComponentBuilderV2 CreateSuccessMessageComponentBuilder(string message, IEmote? emote = null) => new ComponentBuilderV2()
        .WithContainer(builder =>
        {
            string emoteString = emote?.ToString() ?? string.Empty;

            builder.WithAccentColor(Color.Green)
                .WithTextDisplay($"{message} {emoteString}");
        });

    public static ComponentBuilderV2 CreateWarningMessageComponentBuilder(string message, IEmote? emote = null) => new ComponentBuilderV2()
        .WithContainer(builder =>
        {
            string emoteString = emote?.ToString() ?? string.Empty;

            builder.WithAccentColor(Color.Orange)
                .WithTextDisplay($"{message} {emoteString}");
        });

    public static ComponentBuilderV2 CreateFailureMessageComponentBuilder(string message, IEmote? emote = null) => new ComponentBuilderV2()
        .WithContainer(builder =>
        {
            string emoteString = emote?.ToString() ?? string.Empty;

            builder.WithAccentColor(Color.Red)
                .WithTextDisplay($"{message} {emoteString}");
        });

    public static ComponentBuilderV2 CreateColoredMessageComponentBuilder(string message, Color color, IEmote? emote = null) => new ComponentBuilderV2()
        .WithContainer(builder =>
        {
            string emoteString = emote?.ToString() ?? string.Empty;

            builder.WithAccentColor(color)
                .WithTextDisplay($"{message} {emoteString}");
        });

    public static string ToEmote(this bool boolean) => boolean ? ":white_check_mark:" : ":x:";

    public static string ToEnabledDisabled(this bool boolean) => boolean ? "enabled" : "disabled";

    public static Dictionary<string, object> ToDictionary(this IReadOnlyCollection<SocketSlashCommandDataOption> collection) => collection.ToDictionary(option => option.Name, option => option.Value);
}

public enum TitleSize
{
    Default = 0,
    Small = 1 << 0,
    Medium = 1 << 1,
    Big = 1 << 2,
    Mini = 1 << 3
}
