using DataLayer.Model.Guilds.Auditing;
using DataLayer.Model.Guilds.Birthdays;
using DataLayer.Model.Guilds.Emotes;
using DataLayer.Model.Guilds.Generic;
using DataLayer.Model.Guilds.Images;
using DataLayer.Model.Guilds.RoleManagement.ReactionRoles;
using Color = Discord.Color;

namespace DataLayer.Model.Guilds;

public record DiscordGuild
{
    public ulong Id { get; private init; }

    public DiscordGuild(ulong Id)
    {
        this.Id = Id;
        GuildSettings = new() { Guild = this };
        GuildBirthdaySettings = new() { Guild = this };
        GuildAuditingSettings = new() { Guild = this };
    }

    public GuildSettings GuildSettings { get; private init; }
    public GuildBirthdaySettings GuildBirthdaySettings { get; private init; }
    public AuditingSettings GuildAuditingSettings { get; private init; }
    public List<GuildEmote> GuildEmotes { get; } = [];
    public List<GuildImage> GuildImages { get; } = [];
    public List<GuildUserBirthday> UserBirthdays { get; } = [];
    public List<GuildReactionRoleMessage> GuildReactionRoleMessages { get; } = [];
    public List<GuildBirthdayFormatOption> GuildBirthdayFormatOptions { get; } = [];
    public List<GuildBirthdaySidebarColorOption> GuildBirthdaySidebarColorOptions { get; } = [];

    public void AddGuildImage(string authorUrl, string author, string imageUrl, string title, DiscordUser uploader)
        => GuildImages.Add(new(authorUrl, author, imageUrl, title) { Guild = this, Uploader = uploader });

    public void AddUserBirthday(int day, int month, DiscordUser user)
        => UserBirthdays.Add(new(day, month) { Guild = this, User = user });

    public void AddGuildReactionRoleMessage(ulong channelId, ulong messageId)
        => GuildReactionRoleMessages.Add(new(channelId, messageId) { Guild = this });

    public void AddGuildBirthdayFormatOption(string formatString, GuildBirthdayFormatOptionType formatOptionType)
        => GuildBirthdayFormatOptions.Add(new(formatString, formatOptionType) { Guild = this });

    public void AddGuildBirthdaySidebarColorOption(Color color)
        => GuildBirthdaySidebarColorOptions.Add(new(color) { Guild = this });

    public override string ToString() => Id.ToString();
}
