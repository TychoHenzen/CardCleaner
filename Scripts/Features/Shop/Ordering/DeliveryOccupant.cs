using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Ordering;

/// <summary>A delivered item as the incoming-shape check sees it.</summary>
/// <param name="Shapes">Its footprint boxes in world space.</param>
/// <param name="Bottom">The lowest point of the item, never below its feet, in metres above the marker.</param>
/// <param name="Top">The highest point of the item, in metres above the marker.</param>
public readonly record struct DeliveryOccupant(IReadOnlyList<Aabb> Shapes, float Bottom, float Top);
