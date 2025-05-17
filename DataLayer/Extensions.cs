namespace DataLayer;
public static class Extensions
{
    public static Discord.Color NextDiscordColor(this Random random) => new(Convert.ToUInt32(random.Next(Convert.ToInt32(Discord.Color.MaxDecimalValue))));
}
