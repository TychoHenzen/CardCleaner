namespace CardCleaner.Scripts.Features.Card.Models;

/// <summary>One layer of a card face: its kind and, for a gem socket or gem, which of the eight it is.</summary>
public readonly record struct LayerRef(LayerKind Kind, int Index = 0);
