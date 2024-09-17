namespace DataLayer.Model.ServiceModules.Birthdays;

public record BirthdayModule
{
    public ulong BirthdayChannelID { get; set; }

    //public DateTime BirthdaysLastPostedSuccessfully { get; set; }

    public SortedSet<Birthday> Birthdays { get; init; } = [];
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
        }
    }
    public void AddOrCreateBirthdayEntry(int month, int day, params ulong[] userIDs)
    {
        lock (Birthdays)
        {
            Birthday birthday = Birthday.Create(month, day, userIDs);
            RemoveExistingUserBirthdays(userIDs);
            Birthdays.RemoveWhere(bday => bday.UserIDs.Count == 0);
            if (!Birthdays.Add(birthday))
            {
                if (!Birthdays.TryGetValue(birthday, out Birthday existing)) return;

                foreach (ulong userID in userIDs)
                {
                    existing.UserIDs.Add(userID);
                }
            }
        }
    }
}
