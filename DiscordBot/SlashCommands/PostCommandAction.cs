namespace DiscordBot.SlashCommands;

[Flags]
internal enum PostCommandAction
{
    DoNothing = 0,
    SaveServerData = 1 << 0,
    SaveGlobalData = 1 << 1,
    AddServicePresence = 1 << 2 | SaveGlobalData,
    TryRemoveServicePresence = 1 << 3 | SaveGlobalData,
    SaveServerAndAddPresence = SaveServerData | AddServicePresence,
    SaveServerAndTryRemovePresence = SaveServerData | TryRemoveServicePresence,
    SaveAll = SaveServerData | SaveGlobalData,
}
