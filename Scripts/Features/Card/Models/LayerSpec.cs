using Godot;

namespace CardCleaner.Scripts.Features.Card.Models;

/// <summary>
///     Where a layer is drawn: its region of the card (position and size, 0 to 1 over the card) and the sides it
///     shows on.
/// </summary>
public readonly record struct LayerSpec(Rect2 Region, bool RenderOnFront, bool RenderOnBack);
