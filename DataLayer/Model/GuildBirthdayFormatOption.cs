namespace DataLayer.Model;
public record GuildBirthdayFormatOption(string FormatString, GuildBirthdayFormatOptionType FormatOptionType)
{
    public Ulid Id { get; private init; } = Ulid.NewUlid();

    public string FormatString { get; set; } = FormatString;
    public GuildBirthdayFormatOptionType FormatOptionType { get; set; } = FormatOptionType;

    public required DiscordGuild Guild { get; init; }
}

public enum GuildBirthdayFormatOptionType
{
    Invalid,
    Title,
    Description,
    Footer
}
