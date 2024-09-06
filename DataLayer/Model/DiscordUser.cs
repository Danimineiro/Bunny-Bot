using DataLayer.Model.ServiceModules;

namespace DataLayer.Model
{
    public readonly record struct DiscordUser()
    {
        public required ulong UserID { get; init; }

        public required ServicePresence ServicePresence { get; init; } = 0;

        public required DateTime LastSeen { get; init; } = DateTime.UtcNow;
    }
}
