namespace DataLayer.Model.ServiceModules.Birthdays
{
    public record BirthdayModule
    {
        public long BirthdayChannelID { get; set; }

        //public DateTime BirthdaysLastPostedSuccessfully { get; set; }

        public SortedSet<Birthday> Birthdays { get; init; } = [];
    }
}
