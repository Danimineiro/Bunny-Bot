using DataLayer.Components;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBot.TimedActions
{
    [AttributeUsage(AttributeTargets.Method)]
    public class TaskRunner(int days = 0, int hours = 0, int minutes = 0, int seconds = 0) : Attribute
    {
        public readonly TimeSpan time = new(days, hours, minutes, seconds);
    }
    internal class BirthdayTasks
    {
        [TaskRunner(seconds:3)]
        public static async Task Test()
        {
            await Logger.Log("test");
        }
    }
}
