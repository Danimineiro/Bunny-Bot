using DataLayer.Components;

namespace DataLayer.Model.ServiceModules.Birthdays;

public record BirthdayModule
{
    public long BirthdayChannelID { get; set; }

    //public DateTime BirthdaysLastPostedSuccessfully { get; set; }

    public SortedSet<Birthday> Birthdays { get; init; } = [];

    public void AddOrCreateBirthdayEntry(int month, int day, params ulong[] userIDs)
    {
        Birthday birthday = Birthday.Create(month, day, userIDs);
        if (!Birthdays.Add(birthday))
        {
            if (!Birthdays.TryGetValue(birthday, out Birthday existing)) return;

            foreach(ulong userID in userIDs)
            {
                existing.UserIDs.Add(userID);
            }
        }
    }
}
