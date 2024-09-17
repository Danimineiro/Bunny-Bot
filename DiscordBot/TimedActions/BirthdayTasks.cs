using DataLayer.Components;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBot.TimedActions;

internal class BirthdayTasks
{
    [TaskRunner(minutes:15)]
    public static async Task Test()
    {
        await Logger.Log("test");
    }
}
