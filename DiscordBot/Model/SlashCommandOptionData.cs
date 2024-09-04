using System;
using Discord;

namespace DiscordBot.Model;

public readonly record struct SlashCommandOptionData
{
    public required ApplicationCommandOptionType Type { get; init; }
    public required bool IsRequired { get; init; }
    public required bool SupportsAutoComplete { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }

    public static implicit operator SlashCommandOptionBuilder(SlashCommandOptionData data) => new() 
    {
        Type = data.Type,
        IsRequired = data.IsRequired,
        IsAutocomplete = data.SupportsAutoComplete,
        Name = data.Name,
        Description = data.Description
    };
}
