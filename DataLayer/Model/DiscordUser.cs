namespace DataLayer.Model
{
    public readonly record struct DiscordUser : IComparable<DiscordUser>
    {
        public required long UserID { get; init; }

        public required string UserName { get; init; }

        public int CompareTo(DiscordUser other)
        {
            int result = UserName.CompareTo(other.UserName);
            if (result != 0) return result;

            return UserID.CompareTo(other.UserID);
        }
    }
}
