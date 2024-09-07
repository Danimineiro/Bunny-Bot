namespace DataLayer.Model.ServiceModules.Birthdays
{
    public readonly record struct Birthday : IComparable<Birthday>
    {
        public required Ulid Ulid { get; init; }

        public required byte Day { get; init; }

        public required byte Month { get; init; }

        public required List<ulong> UserIDs { get; init; }

        public static Birthday Create(byte Day, byte Month, List<ulong> UserIDs)
        {
            return new()
            {
                Ulid = Ulid.NewUlid(new DateTime(2000, Month, Day)),
                Day = Day,
                Month = Month,
                UserIDs = UserIDs
            };
        }

        public int CompareTo(Birthday other)
        {
            return Ulid.CompareTo(other.Ulid);
        }
    }
}
