using DataLayer.Model.GlobalData.GlobalEmotes;
using DataLayer.Model.GlobalData.GlobalUsers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataLayer.Model.GlobalData;

public record GlobalData
{
    public UserDatas UserDatas { get; init; } = new();

    public ReactionEmoteDatas ReactionEmoteData { get; init; } = new();
}
