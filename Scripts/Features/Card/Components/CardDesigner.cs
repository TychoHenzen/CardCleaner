using System;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Card.Components;

public partial class CardDesigner : Node, ICardComponent
{
    // The size of the baked card mesh (Data/Card/CardMesh.tres); CardDesignerTest fails when they differ, since a
    // designer left at its defaults sizes its card's collider to them.
    private const float DefaultWidth = CardCollider.DefaultWidth;
    private const float DefaultHeight = CardCollider.DefaultHeight;
    private const float DefaultThickness = CardCollider.DefaultThickness;

    // The card's mesh is baked ahead of time (Data/Card/CardMesh.tres), so these only size the collision shape.
    [Export(PropertyHint.Range, "0.1,3.0,0.01")]
    public float Width { get; set; } = DefaultWidth;

    [Export(PropertyHint.Range, "0.1,3.0,0.01")]
    public float Height { get; set; } = DefaultHeight;

    [Export]
    public float Thickness { get; set; } = DefaultThickness;

    public override bool _PropertyCanRevert(StringName property)
    {
        return property.ToString() switch
        {
            nameof(Width) => true,
            nameof(Height) => true,
            nameof(Thickness) => true,
            _ => base._PropertyCanRevert(property)
        };
    }

    public override Variant _PropertyGetRevert(StringName property)
    {
        return property.ToString() switch
        {
            nameof(Width) => DefaultWidth,
            nameof(Height) => DefaultHeight,
            nameof(Thickness) => DefaultThickness,
            _ => base._PropertyGetRevert(property)
        };
    }

    public void Setup(Node cardRoot)
    {
        var collisionShape = cardRoot.GetNodeOrNull<CollisionShape3D>(CardCollider.CollisionNode) ??
                             throw new InvalidOperationException("CardCollision node not found");

        var collisionBoxShape = collisionShape.Shape as BoxShape3D ??
                                throw new InvalidOperationException("CardCollision shape is not BoxShape3D");

        collisionBoxShape.Size = CardCollider.BoxSize(Width, Height, Thickness);
    }
}
