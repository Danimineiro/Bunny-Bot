namespace DiscordBot.Services;

internal interface IAddBirthdayMenuHandler
{
    public void AddContext(ulong userId, ulong guildId);
}
