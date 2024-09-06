using DataLayer.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataLayer.Components
{
    public static class ActiveServerDatas
    {
        public static Dictionary<ulong, ServerData> ServerDatas { get; } = [];
    }
}
