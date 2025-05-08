using DataLayer.Components;
using DataLayer.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Color = Discord.Color;

namespace DataLayer;
public class DiscordDbContext : DbContext
{
    public DbSet<DiscordUser> DiscordUsers { get; private set; }
    public DbSet<DiscordGuild> DiscordGuilds { get; private set; }
    public DbSet<GuildServicePresence> GuildServicePresences { get; private set; }

    public DbSet<GuildEmote> GuildEmojis { get; private set; }
    public DbSet<GuildImage> GuildImages { get; private set; }
    public DbSet<GuildSettings> GuildSettings { get; private set; }
    public DbSet<GuildUserBirthday> GuildUserBirthdays { get; private set; }
    public DbSet<GuildBirthdaySettings> GuildBirthdaySettings { get; private set; }
    public DbSet<GuildReactionRoleMessage> GuildReactionRoleMessages { get; private set; }
    public DbSet<GuildBirthdayFormatOption> GuildBirthdayFormatOptions { get; private set; }
    public DbSet<GuildBirthdaySidebarColorOption> GuildBirthdaySidebarColorOptions { get; private set; }

    public string DbPath { get; }

    public DiscordDbContext() 
        => DbPath = Path.Join(Folders.DataPath, "BotDatabase.db");

    protected override void OnConfiguring(DbContextOptionsBuilder options)
        => options.UseSqlite($"Data Source={DbPath}");

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<Ulid>().HaveConversion<UlidToStringConverter>();
        configurationBuilder.Properties<Color>().HaveConversion<ColorToStringConverter>();


        //.HaveConversion<UlidToBytesConverter>();
    }

    public class UlidToBytesConverter(ConverterMappingHints? mappingHints) : ValueConverter<Ulid, byte[]>(x => x.ToByteArray(), x => new Ulid(x), DefaultHints.With(mappingHints))
    {
        private static readonly ConverterMappingHints DefaultHints = new(16);

        public UlidToBytesConverter() : this(null) { }
    }

    public class UlidToStringConverter(ConverterMappingHints? mappingHints) : ValueConverter<Ulid, string>(x => x.ToString(), x => Ulid.Parse(x), DefaultHints.With(mappingHints))
    {
        private static readonly ConverterMappingHints DefaultHints = new(26);

        public UlidToStringConverter() : this(null) { }
    }

    public class ColorToStringConverter(ConverterMappingHints? mappingHints) : ValueConverter<Color, string>(x => x.ToString(), x => Color.Parse(x, Discord.ColorType.CssHexColor), DefaultHints.With(mappingHints))
    {
        private static readonly ConverterMappingHints DefaultHints = new(26);

        public ColorToStringConverter() : this(null) { }
    }
}
