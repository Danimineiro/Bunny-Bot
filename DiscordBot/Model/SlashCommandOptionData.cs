using System;
using Discord;

namespace DiscordBot.Model;

public readonly record struct SlashCommandOptionData()
{
    public required ApplicationCommandOptionType Type { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }

    /// <summary>
    ///     Gets or sets if the option is required.
    /// </summary>
    public required bool IsRequired { get; init; } = true;

    /// <summary>
    ///     Gets or sets whether or not this options is the first required option for the user to complete. only one option can be default.
    /// </summary>
    public bool IsDefault { get; init; } = false;

    public bool SupportsAutoComplete { get; init; } = false;

    /// <summary>
    ///     Gets or sets the smallest number value the user can input.
    /// </summary>
    public double MinValue { get; init; } = 0;

    /// <summary>
    ///     Gets or sets the largest number value the user can input.
    /// </summary>
    public double MaxValue { get; init; } = byte.MaxValue;

    /// <summary>
    ///     Gets or sets the minimum allowed length for a string input.
    /// </summary>
    public int MinLength { get; init; } = 0;

    /// <summary>
    ///     Gets or sets the maximum allowed length for a string input.
    /// </summary>
    public int MaxLength { get; init; } = byte.MaxValue;

    /// <summary>
    ///     Gets or sets the choices for string and int types for the user to pick from.
    /// </summary>
    public List<ApplicationCommandOptionChoiceProperties> Choices { get; init; }

    /// <summary>
    ///     Gets or sets if this option is a subcommand or subcommand group type, these nested options will be the parameters.
    /// </summary>
    public SlashCommandOptionData[] Options { get; init; }

    /// <summary>
    ///     Gets or sets the allowed channel types for this option.
    /// </summary>
    public ChannelType[] ChannelTypes { get; init; }
    
    public static implicit operator SlashCommandOptionBuilder(SlashCommandOptionData data) => new() 
    {
        Type = data.Type,
        IsAutocomplete = data.SupportsAutoComplete,
        Name = data.Name,
        Description = data.Description,
        IsDefault = data.IsDefault,
        IsRequired = data.IsRequired,
        MinValue = data.MinValue,
        MaxValue = data.MaxValue,
        MinLength = data.MinLength,
        MaxLength = data.MaxLength,
        Choices = data.Choices,
        Options = data.Options.Select(x => (SlashCommandOptionBuilder)x).ToList(),
        ChannelTypes = [.. data.ChannelTypes]
    };
}
