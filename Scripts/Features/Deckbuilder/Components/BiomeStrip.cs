using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>One biome's strip of the preview: its name, the percentage it shows, and the colors it draws in.</summary>
internal readonly record struct BiomeStrip(string BiomeId, string PercentText, Color Fill, Color TextColor);
