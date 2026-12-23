using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>The value a property or argument is to be given, before the engine builds its Variant.</summary>
public sealed record ArgValue(Variant.Type Type)
{
    public bool Flag { get; init; }
    public long Whole { get; init; }
    public double Real { get; init; }

    /// <summary>The text, the node path or string name, or the JSON of a dictionary.</summary>
    public string Text { get; init; } = "";

    /// <summary>The four components of a vector or colour, missing ones zero (a colour's alpha one).</summary>
    public IReadOnlyList<float> Parts { get; init; } = [];

    public IReadOnlyList<ArgValue> Items { get; init; } = [];
}
