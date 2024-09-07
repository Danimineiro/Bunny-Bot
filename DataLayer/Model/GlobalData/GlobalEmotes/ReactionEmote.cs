using Discord;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace DataLayer.Model.GlobalData.GlobalEmotes;

public readonly record struct ReactionEmote
{
    public required ulong EmoteID { get; init; }

    public required string EmoteString { get; init; }

    public required ulong UploaderID { get; init; }
}
