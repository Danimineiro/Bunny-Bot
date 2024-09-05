namespace DataLayer.Model
{
    public readonly record struct DiscordUser : IComparable<DiscordUser>
    {
        public required long UserID { get; init; }

        public required string Username { get; init; }

        public int CompareTo(DiscordUser other)
        {
            int result = Username.CompareTo(other.Username);
            if (result != 0) return result;

            return UserID.CompareTo(other.UserID);
        }
    }
}
