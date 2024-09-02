namespace DataLayer.Model
{
    public record BirthdayData
    {
        public long BirthdayChannelID { get; set; }

        public DateTime BirthdaysLastPostedSuccessfully { get; set; }

        public Dictionary<string, Birthday> Birthdays { get; init; } = [];
    }
}
