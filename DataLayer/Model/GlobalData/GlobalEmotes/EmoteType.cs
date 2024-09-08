using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataLayer.Model.GlobalData.GlobalEmotes;

[Flags]
public enum EmoteType
{
    Invalid = 0,
    Happy = 1,
    Heart = 2,
    Hype = 4,
    Sad = 8
}
