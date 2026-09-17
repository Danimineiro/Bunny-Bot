namespace DataLayer.Model.Guilds.Auditing;

public record MessageDeletedAuditLogProcessedData(int MessageCount, ulong ChannelId)
{
    public Ulid Id { get; private init; } = Ulid.NewUlid();
    public int MessageCount { get; set; } = MessageCount;
    public ulong ChannelId { get; private init; } = ChannelId;
    public int LoggingProcessedForMessageCount { get; set; } = 0;

    public required DiscordUser Target { get; init; }
    public required DiscordAuditLog AuditLog { get; init; }
}
