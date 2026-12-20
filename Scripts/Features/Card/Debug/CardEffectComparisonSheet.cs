using System;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Features.Card.Models.Effects;
using Godot;

namespace CardCleaner.Scripts.Features.Card.Debug;

/// <summary>What a key of the comparison view asks for.</summary>
public enum ComparisonKeyAction
{
    /// <summary>The key means nothing here.</summary>
    None,

    /// <summary>Add 10 cards.</summary>
    AddTen,

    /// <summary>Add 100 cards.</summary>
    AddHundred,

    /// <summary>Remove the added cards.</summary>
    ClearBatch,

    /// <summary>Switch every card's effects off or on.</summary>
    ToggleEffects
}

/// <summary>
///     The text and key rules of the comparison view that need no node: the names of its cells and labels, the readout
///     under the grid and what each key does.
/// </summary>
public static class CardEffectComparisonSheet
{
    /// <summary>Seconds of frames the readout averages over before it shows a new number.</summary>
    public const double ReadoutInterval = 0.5;

    public static ComparisonKeyAction KeyAction(Key key) => key switch
    {
        Key.Key2 => ComparisonKeyAction.AddTen,
        Key.Key3 => ComparisonKeyAction.AddHundred,
        Key.Key0 => ComparisonKeyAction.ClearBatch,
        Key.E => ComparisonKeyAction.ToggleEffects,
        _ => ComparisonKeyAction.None
    };

    /// <summary>The node name of the card and label of one grid cell.</summary>
    public static string CellName(CardRarity rarity, IntensityTier tier) => $"{rarity}_{tier}";

    /// <summary>The label under a grid card: its rarity over its tier.</summary>
    public static string LabelText(CardRarity rarity, IntensityTier tier) => $"{rarity}\n{tier}";

    /// <summary>The name of the batch card at <paramref name="index" />.</summary>
    public static string BatchName(int index) => $"Batch{index}";

    /// <summary>
    ///     The three lines of the readout: how many cards show and whether their effects are on, the frame time and GPU
    ///     time, and the keys.
    /// </summary>
    public static string Readout(int cardCount, bool effectsEnabled, double frameMs, double gpuMs) =>
        FormattableString.Invariant($"{cardCount} cards, effects {(effectsEnabled ? "on" : "off")}\n")
        + FormattableString.Invariant($"frame {frameMs:F1} ms (capped by vsync), GPU {gpuMs:F2} ms\n")
        + "2: +10 cards   3: +100 cards   0: remove them   E: effects on/off";
}
