using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>Ground-plane footprints (x, z) the neighbourhood scenery must stay out of.</summary>
public static class NeighbourhoodBounds
{
    /// <summary>The shop building and the sidewalk in front of it, which the street scenery stays clear of.</summary>
    public static readonly Rect2 ShopAndStreet = new(-16f, -8f, 40f, 24f);

    /// <summary>The shop building alone: its storefront, storage, right arm and expansion lot.</summary>
    public static readonly Rect2 ShopBuilding = new(-8f, -8f, 32f, 20f);
}
