using DataLayer;
using DataLayer.Components;
using DataLayer.Components.Json;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using DiscordBot.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;

namespace DiscordBot;

internal class Program
{
    public static IServiceProvider Services { get; }

    public static DiscordSocketConfig SocketConfig { get; } = new()
    {
        AlwaysDownloadDefaultStickers = false,
        AlwaysDownloadUsers = true,
        AlwaysResolveStickers = true,
        //MessageCacheSize = 32,
        GatewayIntents = GatewayIntents.GuildMembers | GatewayIntents.AllUnprivileged & ~(GatewayIntents.GuildScheduledEvents | GatewayIntents.GuildInvites),
        LogLevel = LogSeverity.Info
    };

    static Program()
    {
        IServiceCollection descriptors = new ServiceCollection();

        descriptors.AddSingleton(SocketConfig);

        descriptors.AddSingleton(LoadLaunchVars());
        descriptors.AddSingleton<DiscordDbContext>();
        descriptors.AddSingleton<DiscordSocketClient>();

        descriptors.AddSingleton<ITimedTasksService, TimedTasksService>();

        descriptors.AddInitializeableSingleton<DiscordClientStartupHandler>();

        descriptors.AddSingleton<IGlobalUserService, DBUserService>();
        descriptors.AddSingleton<IReactionEmoteService, ReactionEmoteService>();
        descriptors.AddSingleton<IDBDiscordGuildService, DBDiscordGuildService>();
        descriptors.AddSingleton<IRandomImageService, RandomImageService>();
        descriptors.AddSingleton<IReactionRoleService, ReactionRoleService>();
        descriptors.AddSingleton<IGuildSettingsService, GuildSettingsService>();
        descriptors.AddSingleton<IBirthdayService, BirthdayService>();

        descriptors.AddInitializeableSingleton<IDiscordClientLogger, DiscordClientLogger>();
        descriptors.AddInitializeableSingleton<IDiscordReactionsService, DiscordEventsService>();

        descriptors.AddSingletonAlsoAs<IDiscordClient, DiscordSocketClient>();

        Services = descriptors.BuildServiceProvider();

        InitializeServices();
    }

    private async static Task Main()
    {
        DiscordDbContext context = Services.GetRequiredService<DiscordDbContext>();
        Task migrationTask = context.Database.MigrateAsync();

        DiscordSocketClient client = Services.GetRequiredService<DiscordSocketClient>();
        LaunchVars launchVars = Services.GetRequiredService<LaunchVars>();

        await migrationTask;

        await client.LoginAsync(TokenType.Bot, launchVars.Token).ConfigureAwait(false);
        await client.StartAsync().ConfigureAwait(false);

        //await CreateDbFromJsonFiles().ConfigureAwait(false);
        await Task.Delay(-1);
    }

    //private static async Task CreateDbFromJsonFiles()
    //{
    //    IGlobalUserService userService = Services.GetRequiredService<IGlobalUserService>();
    //    IGuildDataService guildService = Services.GetRequiredService<IGuildDataService>();
    //    IDiscordClientLogger logger = Services.GetRequiredService<IDiscordClientLogger>();

    //    await logger.LogInformation("Converting the data files into the new SQL structure.", "DBGen");
    //    await logger.LogInformation("Creating the Database.", "DBGen");

    //    using DiscordDbContext dbContext = new();
    //    await dbContext.Database.EnsureDeletedAsync();
    //    await dbContext.Database.EnsureCreatedAsync();

    //    await logger.LogInformation("Filling DiscordGuilds Table.", "DBGen");
    //    await dbContext.AddRangeAsync(guildService.LoadedGuildIDs.Select(id => new DiscordGuild(id)));
    //    await dbContext.SaveChangesAsync();

    //    await logger.LogInformation("Filling DiscordUsers Table.", "DBGen");
    //    await dbContext.AddRangeAsync(userService.DiscordUsers.Select(user => new DiscordUser(user.UserID) { LastSeen = user.LastSeen }));
    //    await dbContext.SaveChangesAsync();

    //    await logger.LogInformation("Adding GuildServicePresences.", "DBGen");
    //    foreach (OldDiscordUser oldUser in userService.DiscordUsers)
    //    {
    //        DiscordUser discordUser = await dbContext.DiscordUsers.FirstAsync(dcUser => dcUser.Id == oldUser.UserID);

    //        foreach ((ulong guildId, ServicePresence presence) in oldUser.ServicePresencePerServer)
    //        {
    //            DiscordGuild discordGuild = await dbContext.DiscordGuilds.FirstAsync(guild => guild.Id == guildId);
    //            dbContext.Add(new GuildServicePresence(presence) { Guild = discordGuild, DiscordUser = discordUser });
    //            await logger.LogInformation($"Added GuildServicePresence for user with id: {discordUser.Id} with Presence of {presence}.", "DBGen");
    //        }
    //    }

    //    await dbContext.SaveChangesAsync();

    //    await logger.LogInformation("Adding GuildDatas into the database.", "DBGen");
    //    foreach (ulong guildId in guildService.LoadedGuildIDs)
    //    {
    //        await logger.LogInformation($"Adding GuildDatas for Guild with id: {guildId}.", "DBGen");
    //        DiscordGuild discordGuild = await dbContext.DiscordGuilds.FirstAsync(guild => guild.Id == guildId);

    //        GuildData guildData = guildService.GetGuildData(guildId);

    //        await logger.LogInformation($"Adding GuildEmotes for Guild with id: {guildId}.", "DBGen");
    //        foreach ((EmoteType emoteType, List<ReactionEmote> emotes) in guildData.ReactionEmoteData.EmoteReactions)
    //        {
    //            foreach (ReactionEmote emote in emotes)
    //            {
    //                DiscordUser uploader = await dbContext.DiscordUsers.FirstAsync(user => user.Id == emote.UploaderID);
    //                dbContext.Add(new GuildEmote(emote.EmoteID, emoteType, emote.EmoteString) { Guild = discordGuild, Uploader = uploader });
    //                await logger.LogInformation($"Added GuildEmote for Guild with id: {guildId} with emoteId: {emote.EmoteID} and type: {emoteType}.", "DBGen");
    //            }
    //        }

    //        GuildSettings guildSettings = discordGuild.GuildSettings;
    //        SettingsModule settingsModule = guildData.SettingsModule;

    //        guildSettings.LoggingChannelId = settingsModule.LoggingChannelID;
    //        guildSettings.LoggingEnabled = settingsModule.LoggingEnabled;
    //        guildSettings.LoggingIntervalHours = settingsModule.LoggingIntervalHours;
    //        guildSettings.ServerTimeOffset = settingsModule.ServerTimeOffset;
    //        await logger.LogInformation($"Added GuildSettings {guildSettings}.", "DBGen");

    //        await logger.LogInformation("Adding GuildImages.", "DBGen");
    //        foreach (DiscordImage image in guildData.ImageModule.RandomImages)
    //        {
    //            DiscordUser uploader = await dbContext.DiscordUsers.FirstAsync(user => user.Id == image.UserID);
    //            discordGuild.AddGuildImage(image.AuthorUrl, image.Author, image.ImageUrl, image.Title, uploader);
    //        }

    //        await logger.LogInformation("Adding ReactionRoleMessages.", "DBGen");
    //        foreach (ReactionRoleMessage message in guildData.ReactionRoleModule.ReactionRoleMessages.Values)
    //        {
    //            discordGuild.AddGuildReactionRoleMessage(message.ChannelID, message.MessageID);
    //            GuildReactionRoleMessage reactionRoleMessage = discordGuild.GuildReactionRoleMessages[^1];

    //            foreach ((string emoteString, ulong roleId) in message.EmojiRoleDic)
    //            {
    //                reactionRoleMessage.AddReactionEmote(emoteString, roleId);
    //            }
    //        }

    //        await logger.LogInformation("Adding BirthdayModule data.", "DBGen");
    //        BirthdayModule birthdayModule = guildData.BirthdayModule;
    //        foreach (Birthday entry in birthdayModule.Birthdays)
    //        {
    //            foreach (ulong userId in entry.UserIDs)
    //            {
    //                if (await dbContext.DiscordUsers.FirstOrDefaultAsync(user => user.Id == userId) is not DiscordUser user)
    //                {
    //                    await logger.LogWarning($"Tried to add birthday {entry} to user with Id: {userId}, but couldn't find the user in the DBContext.", "DBGen");
    //                    await logger.LogInformation($"Manually readding user with ID: {userId}.", "DBGen");

    //                    try
    //                    {
    //                        await dbContext.SaveChangesAsync();
    //                        await logger.LogInformation($"Saved DB Changes", "DBGen");

    //                        dbContext.Add(user = new DiscordUser(userId));
    //                        await dbContext.SaveChangesAsync();

    //                        await logger.LogInformation($"Successfully readded user with ID: {userId}.", "DBGen");
    //                        discordGuild.AddUserBirthday(entry.Day, entry.Month, user);
    //                    }
    //                    catch (Exception ex)
    //                    {
    //                        await logger.Log($"Failed attempting to add user with ID: {userId}.", LogSeverity.Error, ex, "DBGen");
    //                    }

    //                    continue;
    //                }

    //                discordGuild.AddUserBirthday(entry.Day, entry.Month, user);

    //                if (birthdayModule.MissingUsers.ContainsKey(userId))
    //                {
    //                    discordGuild.UserBirthdays[^1].WasMissingLastPostAttempt = true;
    //                    await logger.LogInformation($"Added missing flag to user birthday of user with Id: {userId}.", "DBGen");
    //                }
    //            }
    //        }

    //        await logger.LogInformation("Adding BirthdayModule embed formatting options.", "DBGen");
    //        foreach (string formatString in birthdayModule.EmbedTitles.Values)
    //        {
    //            discordGuild.AddGuildBirthdayFormatOption(formatString, GuildBirthdayFormatOptionType.Title);
    //        }

    //        foreach (string formatString in birthdayModule.EmbedDescriptions.Values)
    //        {
    //            discordGuild.AddGuildBirthdayFormatOption(formatString, GuildBirthdayFormatOptionType.Description);
    //        }

    //        foreach (string formatString in birthdayModule.EmbedFooters.Values)
    //        {
    //            discordGuild.AddGuildBirthdayFormatOption(formatString, GuildBirthdayFormatOptionType.Footer);
    //        }

    //        foreach (Color color in birthdayModule.EmbedSidebarColors.Values)
    //        {
    //            discordGuild.AddGuildBirthdaySidebarColorOption(color);
    //        }

    //        await logger.LogInformation($"Adding GuildBirthdaySettings.", "DBGen");
    //        discordGuild.GuildBirthdaySettings.BirthdayChannelId = birthdayModule.BirthdayChannelID;
    //        discordGuild.GuildBirthdaySettings.EnablePosting = birthdayModule.EnablePosting;
    //        discordGuild.GuildBirthdaySettings.DailyPostingTime = birthdayModule.DailyPostingTime;
    //        discordGuild.GuildBirthdaySettings.LastDayPosted = birthdayModule.LastDayPosted;

    //        await logger.LogInformation($"Completed adding GuildDatas for Guild with id: {guildId}.", "DBGen");
    //    }

    //    await dbContext.SaveChangesAsync();

    //    Console.WriteLine();
    //}

    public static LaunchVars LoadLaunchVars()
    {
        Directory.CreateDirectory($@"{FolderHelper.DataPath}/");
        using FileStream stream = File.OpenRead($@"{FolderHelper.DataPath}/launchSettings.json");
        return JsonSerializer.Deserialize<LaunchVars>(stream, JsonOptions.Options) ?? throw new JsonException();
    }

    private static void InitializeServices()
    {
        foreach (IServiceInitializable item in Services.GetServices<IServiceInitializable>()) item.InitService();
    }
}
