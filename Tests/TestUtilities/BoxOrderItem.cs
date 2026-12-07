using CardCleaner.Scripts.Features.Shop.Ordering;
using Godot;

namespace CardCleaner.Tests.TestUtilities;

/// <summary>An order item whose delivered scene is a plain box, for tests that need a box of a chosen height.</summary>
public static class BoxOrderItem
{
    /// <summary>
    ///     A box with a furniture box's floor space (1 x 0.8 m) standing on its origin, sold under the card shelf's id,
    ///     which a new shop has unlocked.
    /// </summary>
    public static OrderItem OfHeight(float height)
    {
        var root = new Node3D { Name = "Box" };
        var collider = new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(1f, height, 0.8f) },
            Position = new Vector3(0f, height / 2f, 0f)
        };
        root.AddChild(collider);
        collider.Owner = root;
        var scene = new PackedScene();
        scene.Pack(root);
        root.Free();
        return new OrderItem { Id = "shelf_unit", DisplayName = "Tall box", Price = 1, Scene = scene };
    }
}
