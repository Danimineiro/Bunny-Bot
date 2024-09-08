using DataLayer.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ServerDataValidator.Update.UpdateModel
{
    internal readonly record struct OldBirthdays
    {
        public long Channel { get; init; }

        public OldBirthday[] Birthdays { get; init; }
    }
}
