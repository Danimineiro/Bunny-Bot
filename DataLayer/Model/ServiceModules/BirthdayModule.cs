namespace DataLayer.Model.ServiceModules
{
    public record BirthdayModule
    {
        public long BirthdayChannelID { get; set; }

        public DateTime BirthdaysLastPostedSuccessfully { get; set; }

        public Dictionary<string, List<DiscordUser>> Birthdays { get; init; } = [];
    }
}
