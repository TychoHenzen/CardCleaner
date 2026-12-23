using Godot;

namespace CardCleaner.Scripts.Features.CardStacks.Models;

/// <summary>The sizes of the two straps crossed round a deck.</summary>
public readonly record struct DeckStraps(Vector3 Across, Vector3 Along);
