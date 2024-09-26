using Discord;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace DataLayer.Model.ServiceModules.Birthdays;

public sealed class BirthdayModule
{
    public ulong BirthdayChannelID { get; set; }

    public bool EnablePosting { get; set; }

    public TimeOnly DailyPostingTime { get; set; }

    public DateOnly LastDayPosted { get; set; }

    public ConcurrentDictionary<Ulid, Color> EmbedSidebarColors { get; init; } = [];

    public ConcurrentDictionary<Ulid, string> EmbedTitles { get; init; } = [];

    public ConcurrentDictionary<Ulid, string> EmbedDescriptions { get; init; } = [];

    public ConcurrentDictionary<Ulid, string> EmbedFooters { get; init; } = [];

    public ConcurrentDictionary<ulong, DateTime> MissingUsers { get; init; } = [];

    public SortedSet<Birthday> Birthdays { get; init; } = [];

    [JsonIgnore]
    public const long TicksYearAverage = TimeSpan.TicksPerDay * 365L + TimeSpan.TicksPerHour * 6L;

    #region BirthdayFunctions
    public void RemoveExistingUserBirthdays(params ulong[] userIDs)
    {
        lock (Birthdays)
        {
            foreach (Birthday readingBDay in Birthdays)
            {
                foreach (ulong id in userIDs)
                {
                    readingBDay.UserIDs.Remove(id);
                }
            }

            Birthdays.RemoveWhere(bd => bd.UserIDs.Count == 0);
        }
    }

    public Birthday GetBirthdayAfter(Birthday birthday)
    {
        lock (Birthdays)
        {
            Birthday minBirthday = Birthdays.MinBy(collectionDay =>
            {
                long tickDifference = collectionDay.Ulid.Time.Ticks - birthday.Ulid.Time.Ticks;
                if (collectionDay.CompareTo(birthday) < 1) return tickDifference + TicksYearAverage;
                return tickDifference;
            });

            if (minBirthday.Ulid.Time >= birthday.Ulid.Time) return minBirthday;

            return Birthdays.Min();
        }
    }

    public bool TryGetExistingUserBirthday(ulong userID, [NotNullWhen(true)] out Birthday? birthday)
    {
        lock (Birthdays)
        {
            foreach (Birthday readingBDay in Birthdays)
            {
                if (!readingBDay.UserIDs.Contains(userID)) continue;
                birthday = readingBDay;
                return true;
            }
        }

        birthday = null;
        return false;
    }

    public void AddOrCreateBirthdayEntry(int month, int day, params ulong[] userIDs)
    {
        lock (Birthdays)
        {
            Birthday birthday = Birthday.Create(month, day, userIDs);
            RemoveExistingUserBirthdays(userIDs);
            Birthdays.RemoveWhere(bday => bday.UserIDs.Count == 0);
            if (Birthdays.Add(birthday)) return;

            if (!Birthdays.TryGetValue(birthday, out Birthday existing)) return;

            foreach (ulong userID in userIDs)
            {
                existing.UserIDs.Add(userID);
            }
        }
    }

    public bool TryGetBirthday(int month, int day, out Birthday birthday)
    {
        lock (Birthdays)
        {
            return Birthdays.TryGetValue(Birthday.Create(month, day), out birthday);
        }
    }

    public bool AddMissingUser(ulong userID) => MissingUsers.TryAdd(userID, DateTime.UtcNow);
    #endregion

    #region AddOptions
    public Ulid AddEmbedSidebarColor(Color color)
    {
        Ulid ulid = Ulid.NewUlid();
        EmbedSidebarColors[ulid] = color;
        return ulid;
    }

    public Ulid AddEmbedTitle(string title)
    {
        Ulid ulid = Ulid.NewUlid();
        EmbedTitles[ulid] = title;
        return ulid;
    }

    public Ulid AddEmbedDescription(string description)
    {
        Ulid ulid = Ulid.NewUlid();
        EmbedDescriptions[ulid] = description;
        return ulid;
    }

    public Ulid AddEmbedFooter(string footer)
    {
        Ulid ulid = Ulid.NewUlid();
        EmbedFooters[ulid] = footer;
        return ulid;
    }
    #endregion

    #region Randoms
    [JsonIgnore]
    public Color RandomColor
    {
        get
        {
            int count = EmbedSidebarColors.Count;
            if (count == 0) return Color.Gold;

            return EmbedSidebarColors.ElementAt(Random.Shared.Next(0, EmbedSidebarColors.Count)).Value;
        }
    }

    [JsonIgnore]
    public string RandomTitle
    {
        get
        {
            int count = EmbedTitles.Count;
            if (count == 0) return "Happy Birthday!";

            return EmbedTitles.ElementAt(Random.Shared.Next(0, EmbedTitles.Count)).Value;
        }
    }

    [JsonIgnore]
    public string RandomDescription
    {
        get
        {
            int count = EmbedDescriptions.Count;
            if (count == 0) return "it's {0}'s birthday today!";

            return EmbedDescriptions.ElementAt(Random.Shared.Next(0, EmbedDescriptions.Count)).Value;
        }
    }

    [JsonIgnore]
    public string RandomFooter
    {
        get
        {
            int count = EmbedFooters.Count;
            if (count == 0) return "everyone wish them a wonderful day :3";

            return EmbedFooters.ElementAt(Random.Shared.Next(0, count)).Value;
        }
    }
    #endregion
}
