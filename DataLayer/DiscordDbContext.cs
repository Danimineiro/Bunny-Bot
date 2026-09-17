using DataLayer.Model;
using DataLayer.Model.Guilds;
using DataLayer.Model.Guilds.Auditing;
using DataLayer.Model.Guilds.AutoRemove;
using DataLayer.Model.Guilds.Birthdays;
using DataLayer.Model.Guilds.Emotes;
using DataLayer.Model.Guilds.Generic;
using DataLayer.Model.Guilds.Images;
using DataLayer.Model.Guilds.RoleManagement.AutoRemoval;
using DataLayer.Model.Guilds.RoleManagement.ReactionRoles;
using DataLayer.Model.Guilds.UserLogs;
using DataLayer.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Color = Discord.Color;

namespace DataLayer;

public class DiscordDbContext : DbContext
{
    /// <summary>
    ///     Kind of a hack, wanna remove that when I have a better solution
    /// </summary>
    public static SemaphoreSlim DbContextSemaphore { get; } = new(1, 1);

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
    public DbSet<AuditingSettings> GuildAuditSettings { get; private set; }
    public DbSet<DiscordAuditLog> DiscordAuditLogs { get; private set; }
    public DbSet<MessageDeletedAuditLogProcessedData> MessageDeletedAuditLogDatas { get; private set; }
    public DbSet<RoleDependency> RoleDependencies { get; private set; }
    public DbSet<RoleWithDependency> RoleWithDependencies { get; private set; }
    public DbSet<AutoRemovalSettings> AutoRemovalSettings { get; private set; }
    public DbSet<Role_AutoRemovalCondition> Role_AutoRemovalConditions { get; private set; }
    public DbSet<AutoRemovalForumTag> AutoRemovalForumTags { get; private set; }
    public DbSet<GuildUserInformation> GuildUserInformations { get; private set; }
    public DbSet<GuildUserRestrictionLogEntry> GuildUserRestrictionLogEntries { get; set; }
    public DbSet<GuildChannel> GuildChannels { get; private set; }
    public DbSet<GuildMessage> GuildMessage { get; private set; }

    public string DbPath { get; }

    public DiscordDbContext()
        => DbPath = Path.Join(FolderHelper.DataPath, "BotDatabase.db");

    protected override void OnConfiguring(DbContextOptionsBuilder options)
        //=> options.UseSqlite($"Data Source={DbPath}");

     => options.UseSqlite($"Data Source={Path.GetFullPath("../Data/BotDatabase.db")}");

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<Ulid>().HaveConversion<UlidToStringConverter>();
        configurationBuilder.Properties<Color>().HaveConversion<ColorToStringConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DiscordUser>().Navigation(user => user.ServicePresences).AutoInclude();

        modelBuilder.Entity<DiscordGuild>().Navigation(guild => guild.GuildEmotes).AutoInclude();
        modelBuilder.Entity<DiscordGuild>().Navigation(guild => guild.GuildSettings).AutoInclude();
        modelBuilder.Entity<DiscordGuild>().Navigation(guild => guild.GuildBirthdaySettings).AutoInclude();
        modelBuilder.Entity<DiscordGuild>().Navigation(guild => guild.GuildAuditingSettings).AutoInclude();

        modelBuilder.Entity<GuildEmote>().Navigation(emote => emote.Guild).AutoInclude();
        modelBuilder.Entity<GuildEmote>().Navigation(emote => emote.Guild).AutoInclude();

        modelBuilder.Entity<GuildImage>().Navigation(image => image.Guild).AutoInclude();
        modelBuilder.Entity<GuildImage>().Navigation(image => image.Uploader).AutoInclude();

        modelBuilder.Entity<GuildSettings>().Navigation(settings => settings.Guild).AutoInclude();

        modelBuilder.Entity<GuildUserBirthday>().Navigation(birthday => birthday.User).AutoInclude();
        modelBuilder.Entity<GuildUserBirthday>().Navigation(birthday => birthday.Guild).AutoInclude();

        modelBuilder.Entity<GuildServicePresence>().Navigation(presence => presence.Guild).AutoInclude();
        modelBuilder.Entity<GuildServicePresence>().Navigation(presence => presence.User).AutoInclude();

        modelBuilder.Entity<GuildBirthdaySettings>().Navigation(settings => settings.Guild).AutoInclude();

        modelBuilder.Entity<GuildReactionRoleMessage>().Navigation(message => message.Guild).AutoInclude();
        modelBuilder.Entity<GuildReactionRoleMessage>().Navigation(message => message.GuildReactionRoleMessageEmotes).AutoInclude();

        modelBuilder.Entity<GuildBirthdayFormatOption>().Navigation(option => option.Guild).AutoInclude();

        modelBuilder.Entity<GuildReactionRoleMessageEmote>().Navigation(emote => emote.GuildReactionRoleMessage).AutoInclude();

        modelBuilder.Entity<GuildBirthdaySidebarColorOption>().Navigation(option => option.Guild).AutoInclude();

        modelBuilder.Entity<AuditingSettings>().Navigation(settings => settings.Guild).AutoInclude();

        modelBuilder.Entity<MessageDeletedAuditLogProcessedData>().Navigation(data => data.Target).AutoInclude();
        modelBuilder.Entity<MessageDeletedAuditLogProcessedData>().Navigation(data => data.AuditLog).AutoInclude();

        modelBuilder.Entity<Role_AutoRemovalCondition>().Navigation(data => data.Guild).AutoInclude();

        modelBuilder.Entity<AutoRemovalForumTag>().Navigation(data => data.Guild).AutoInclude();
        modelBuilder.Entity<AutoRemovalSettings>().Navigation(data => data.Guild).AutoInclude();
        modelBuilder.Entity<GuildUserInformation>().Navigation(data => data.Guild).AutoInclude();

        modelBuilder.Entity<GuildUserRestrictionLogEntry>().Navigation(data => data.Guild).AutoInclude();
        modelBuilder.Entity<GuildUserRestrictionLogEntry>().Navigation(data => data.User).AutoInclude();

        modelBuilder.Entity<GuildChannel>().Navigation(data => data.Guild).AutoInclude();
        modelBuilder.Entity<GuildMessage>().Navigation(data => data.Channel).AutoInclude();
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
