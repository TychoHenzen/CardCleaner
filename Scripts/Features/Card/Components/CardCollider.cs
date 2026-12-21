using Godot;

namespace CardCleaner.Scripts.Features.Card.Components;

/// <summary>
///     The size of a card's collision box. The card's mesh is baked ahead of time (<c>Data/Card/CardMesh.tres</c>), so
///     <see cref="CardDesigner" /> only sizes the collider, and a designer left at its defaults must match the mesh.
/// </summary>
public static class CardCollider
{
    /// <summary>The width of the baked card mesh in metres.</summary>
    public const float DefaultWidth = 0.32f;

    /// <summary>The height of the baked card mesh in metres.</summary>
    public const float DefaultHeight = 0.45f;

    /// <summary>The thickness of the baked card mesh in metres.</summary>
    public const float DefaultThickness = 0.005f;

    /// <summary>The node of the card whose box shape is sized.</summary>
    public const string CollisionNode = "CardCollision";

    /// <summary>The box a card lies flat in: width across X, thickness along Y and height along Z.</summary>
    public static Vector3 BoxSize(float width, float height, float thickness) => new(width, thickness, height);
}
