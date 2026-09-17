using DataLayer.Model.Guilds;

namespace DataLayer.Model.Guilds.Birthdays;
public record GuildBirthdayFormatOption(string FormatString, GuildBirthdayFormatOptionType FormatOptionType)
{
    private GuildBirthdayFormatOptionType formatOptionType = FormatOptionType;

    public Ulid Id { get; private init; } = Ulid.NewUlid();

    public string FormatString { get; set; } = FormatString;
    public GuildBirthdayFormatOptionType FormatOptionType
    {
        get => formatOptionType;
        set
        {
            if (value is GuildBirthdayFormatOptionType.Invalid or GuildBirthdayFormatOptionType.Color) 
                throw new ArgumentOutOfRangeException(nameof(FormatOptionType), $"The {nameof(FormatOptionType)} of {nameof(GuildBirthdayFormatOption)} cannot be set to {value}.");

            formatOptionType = value;
        }
    }

    public required DiscordGuild Guild { get; init; }
}
