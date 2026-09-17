using DataLayer.Components.Services;
using DataLayer.Components.Services.Birthdays;
using DataLayer.Components.Services.Commands;
using DataLayer.Components.Services.Guild;
using DataLayer.Model.Guilds.Birthdays;
using DataLayer.Model.Guilds.Emotes;
using DataLayer.Utils;
using Discord;
using Discord.WebSocket;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using System.Numerics;
using System.Text;
using Color = Discord.Color;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class BirthdaySettingsCommandManager(IBirthdayService birthdays, IReactionEmoteService emotes, IDiscordClientLogger logger) : IInjectableCommand<BirthdaySettingsCommandManager>
{
    private const string OptionTypeKey = "option_type";
    private const string OptionActionKey = "option_action";
    private const string ParameterKey = "parameter";

    public static string CommandName => "settings birthdays edit_embed_options";

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        GuildBirthdayFormatOptionType optionType = parms[OptionTypeKey] switch
        {
            "title" => GuildBirthdayFormatOptionType.Title,
            "description" => GuildBirthdayFormatOptionType.Description,
            "footer" => GuildBirthdayFormatOptionType.Footer,
            "color" => GuildBirthdayFormatOptionType.Color,
            _ => GuildBirthdayFormatOptionType.Invalid
        };

        switch (parms[OptionActionKey])
        {
            case "add":
                await HandleAdding(command, parms, optionType);
                break;

            case "remove":
                await HandleRemoval(command, parms, optionType);
                break;

            case "list":
                await HandleListing(command, parms, optionType);
                break;

            default:
                throw new UserErrorException($"The option action {parms[OptionActionKey]} is invalid.", "Use one of \"add\", \"remove\" or \"list\".");
        }
    }

    private async Task HandleListing(SocketSlashCommand command, Dictionary<string, object> parms, GuildBirthdayFormatOptionType optionType)
    {
        if (optionType == GuildBirthdayFormatOptionType.Color)
        {
            await HandleListingColors(command);
            return;
        }

        ulong guildId = command.GetGuildId();

        StringBuilder messageBuilder = new($"### {optionType}s in pool:\n");
        foreach (GuildBirthdayFormatOption option in birthdays.GetAllGuildBirthdayFormatOptions(guildId, optionType))
        {
            messageBuilder.AppendLine($"Id: `{option.Id}`\t{optionType}: {option.FormatString}");
        }

        await command.ModifyOriginalResponseAsync(message => message.Content = messageBuilder.ToString());
    }

    public async Task HandleListingColors(SocketSlashCommand command)
    {
        ulong guildId = command.GetGuildId();

        List<GuildBirthdaySidebarColorOption> options = await birthdays.GetAllSidebarColorOptions(guildId);

        if (options.Count == 0)
        {
            await command.ModifyOriginalResponseAsync(message =>
            {
                message.Content = $"Unfortunately, there were no colors to show you. {emotes.RandomEmote(guildId, EmoteType.Sad)}";
            });
            return;
        }

        const int multiplicator = 25;
        int width = multiplicator * 10;
        int height = multiplicator * options.Count;

        SixLabors.ImageSharp.Image image = new Image<Bgr24>(width, height);

        int index = 0;
        StringBuilder messageBuilder = new("### Colors in order:\n```");
        foreach (GuildBirthdaySidebarColorOption option in options)
        {
            Color color = option.Color;
            Ulid id = option.Id;

            image.Mutate(x =>
            {
                PointF[] points =
                [
                    new PointF(0f, multiplicator * index), //shift height by 25f every iteration
                    new PointF(multiplicator * 10, multiplicator * index),
                    new PointF(multiplicator * 10, multiplicator * (index + 1)),
                    new PointF(0f, multiplicator * (index + 1)),
                ];

                Vector4 vector = new(color.R / 255f, color.G / 255f, color.B / 255f, 255f);
                x.FillPolygon(new SixLabors.ImageSharp.Color(vector), points);

                index++;
            });

            messageBuilder.AppendLine($"ID: {id}, color: {color}, (R: {color.R:000}, G: {color.G:000}, B: {color.B:000})");
        }
        messageBuilder.Append("```");

        await using MemoryStream stream = new();
        await image.SaveAsync(stream, new PngEncoder());
        stream.Position = 0;

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content = messageBuilder.ToString();
            message.Attachments = new FileAttachment[] { new(stream, "colors.png") };
        });
    }

    private async Task HandleAdding(SocketSlashCommand command, Dictionary<string, object> parms, GuildBirthdayFormatOptionType optionType)
    {
        if (optionType == GuildBirthdayFormatOptionType.Color)
        {
            await HandleAddingColor(command, parms, optionType);
            return;
        }

        ulong guildId = command.GetGuildId();
        string parameter = GetParameter(parms);

        await birthdays.AddEmbedFormatOption(guildId, optionType, parameter);
        await logger.LogInformation($"The user: {command.User.Id} added a new birthday embed option of type: {optionType} to guild {guildId}.", "BDOptions");

        await command.ModifyOriginalResponseAsync(message => message.Content = $"Added the new {optionType}: {parameter}.");
    }

    private async Task HandleAddingColor(SocketSlashCommand command, Dictionary<string, object> parms, GuildBirthdayFormatOptionType optionType)
    {
        ulong guildId = command.GetGuildId();

        Color color = GetParameter(parms, valueString =>
        {
            if (!Color.TryParse(valueString.ToString(), out Color color)) throw new UserErrorException("The given parameter could not be parsed as a color.", "Please provide a hex string like '#FFFFFF'.");
            return color;
        });

        await birthdays.AddEmbedSideColor(guildId, color);

        EmbedBuilder builder = new()
        {
            Author = new()
            {
                Name = command.User.GlobalName,
                IconUrl = command.User.GetAvatarUrl()
            },
            Color = color,
            Title = "Color added",
            Description = "Your color was added successfully.",
            Footer = new()
            {
                IconUrl = emotes.RandomEmote(guildId, EmoteType.Happy).Url,
                Text = "You did it :3"
            },
            Timestamp = DateTimeOffset.UtcNow
        };

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Embed = builder.Build();
        });

        await logger.Log($"A user added the color {color} to their birthday settings");
        return;
    }

    private async Task HandleRemoval(SocketSlashCommand command, Dictionary<string, object> parms, GuildBirthdayFormatOptionType optionType)
    {
        ulong guildId = command.GetGuildId();

        Ulid ulid = GetParameter(parms, idString =>
        {
            if (!Ulid.TryParse(idString, out Ulid ulid)) throw new UserErrorException($"Your input parameter '{idString}' could not be parsed as an Ulid.", "Please check that the Id provided was pasted correctly.");
            return ulid;
        });

        if (optionType == GuildBirthdayFormatOptionType.Color)
        {
            if (!await birthdays.TryRemoveEmbedSideColor(guildId, ulid)) throw new UserErrorException($"Couldn't find a color with the given Id of {ulid}.", "Please check that the Id provided was pasted correctly.");
            await logger.LogInformation($"The user: {command.User.Id} deleted the birthday embed {optionType} option: {ulid} from the guild: {guildId}.", "BDOptions");

            await command.ModifyOriginalResponseAsync(message => message.Content = "Successfully deleted a color.");
            return;
        }

        if (!await birthdays.TryRemoveEmbedFormatOption(guildId, ulid)) throw new UserErrorException($"Couldn't find a format option with the given Id of {ulid}.", "Please check that the Id provided was pasted correctly.");
        await logger.LogInformation($"The user: {command.User.Id} deleted the birthday embed {optionType} option: {ulid} from the guild: {guildId}.", "BDOptions");

        await command.ModifyOriginalResponseAsync(message => message.Content = "Successfully deleted a format option.");
    }

    private static TType GetParameter<TType>(Dictionary<string, object> parms, Func<ReadOnlySpan<char>, TType> parser)
    {
        if (GetParameter(parms) is not string valueString) throw new CommandHandlerException("The optional parameter couldn't be parsed as a string.");
        return parser(valueString);
    }

    private static string GetParameter(Dictionary<string, object> parms)
    {
        if (!parms.TryGetValue(ParameterKey, out object? value)) throw new UserErrorException("The optional parameter is required for this command.");
        if (value is not string valueString) throw new CommandHandlerException("The optional parameter couldn't be parsed as a string.");
        return valueString;
    }
}
