using Godot;

namespace CardCleaner.Scripts.Features.Shop.Checkout;

/// <summary>
///     A still copy of a stock item's visible meshes and printed labels, made when a customer hands the real body over
///     at the checkout, so the counter can show the item that is being sold. The copy has no script, collision or
///     physics. Its origin is the centre of its base, and a flat item (a card, a booster) is laid on its widest face.
///     Only the meshes decide its size: a label is printed on a face and adds nothing to it.
/// </summary>
public sealed class StockItemLook : IStockLook
{
    private StockItemLook(Node3D node, Vector3 size)
    {
        Node = node;
        Size = size;
    }

    /// <summary>The copy's root. It sits outside the tree until the counter adopts it.</summary>
    public Node3D Node { get; }

    /// <summary>The copy's size once laid, from <see cref="StockLayout" />.</summary>
    public Vector3 Size { get; }

    /// <summary>Copies the visible parts of <paramref name="body" />, or null when it shows no mesh.</summary>
    public static StockItemLook? Capture(Node3D body)
    {
        var parts = new VisibleParts();
        parts.Collect(body, Transform3D.Identity);
        if (!parts.HasMesh)
        {
            parts.FreeCopies();
            return null;
        }

        var laid = StockLayout.Plan(parts.Bounds());
        return new StockItemLook(parts.Under(laid.Placed), laid.Size);
    }

    /// <summary>Frees a copy that was never put in the tree.</summary>
    public void Discard()
    {
        if (GodotObject.IsInstanceValid(Node) && !Node.IsInsideTree() && Node.GetParent() == null)
            Node.Free();
    }
}
