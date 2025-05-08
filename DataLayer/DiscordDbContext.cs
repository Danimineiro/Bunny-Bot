using DataLayer.Components;
using DataLayer.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace DataLayer;
public class DiscordDbContext : DbContext
{
    public DbSet<DiscordUser> DiscordUsers { get; set; }
    public DbSet<DiscordGuild> DiscordGuilds { get; set; }
    public DbSet<GuildServicePresence> GuildServicePresences { get; set; }
    public DbSet<GuildEmote> GuildEmojis { get; set; }
    public DbSet<GuildSettings> GuildSettings { get; set; }

    public string DbPath { get; }

    public DiscordDbContext()
    {
        DbPath = Path.Join(Folders.DataPath, "BotDatabase.db");
    }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
        => options.UseSqlite($"Data Source={DbPath}");

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder
            .Properties<Ulid>()
            .HaveConversion<UlidToStringConverter>()
            .HaveConversion<UlidToBytesConverter>();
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
}
