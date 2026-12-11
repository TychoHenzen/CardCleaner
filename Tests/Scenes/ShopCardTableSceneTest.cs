using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Shop.Furniture;
using CardCleaner.Scripts.Features.Shop.Shelves;
using CardCleaner.Tests.Features.Shop;
using CardCleaner.Tests.TestUtilities;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
///     The shop's starting card display is a card table: its eight card places lie side by side in one row on one flat
///     top between 0.7 and 1.0 m above the floor, and no part of the furniture sits above any of them, as a display
///     case's top or a rack's upper board would.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopCardTableSceneTest
{
    private const string CardTablePath = "World/Furniture/CardShelf";
    private const int Places = 8;
    private const float MinTopHeight = 0.7f;
    private const float MaxTopHeight = 1.0f;
    private const float Flat = 0.001f;

    // How far above a place's surface a part of the furniture counts as over it. The place's own mat is thinner.
    private const float Over = 0.01f;

    private Node3D _shop = null!;

    [BeforeTest]
    public async Task Setup()
    {
        _shop = ShopSceneServices.Instantiate();
        ShopScenePlayer.Sideline(_shop);
        AddNode(_shop);
        await ISceneRunner.SyncPhysicsFrame;
    }

    [AfterTest]
    public static void Teardown() => TestServices.Reset();

    [TestCase]
    public void E1_TheStartingCardDisplayHasEightPlacesSideBySideOnOneFlatTop()
    {
        var piece = _shop.GetNode<Node3D>(CardTablePath);
        var table = piece.GetNode<CardShelf>(PlacedFurniture.ContentName);
        var places = table.Slots.Select(place => table.ToLocal(place.GlobalPosition)).ToList();

        AssertThat(places.Count).IsEqual(Places);
        var heights = places.Select(place => place.Y).ToList();
        AssertBool(heights.Max() - heights.Min() <= Flat && heights.All(y => y is >= MinTopHeight and <= MaxTopHeight))
            .OverrideFailureMessage($"the places lie at {string.Join(", ", heights)} m, not on one top 0.7 to 1.0 m "
                                    + "above the floor")
            .IsTrue();

        // Side by side: one row along the table, each place a card's width or more from the next.
        var row = places.OrderBy(place => place.X).ToList();
        for (var i = 0; i + 1 < row.Count; i++)
        {
            AssertBool(Mathf.Abs(row[i].Z - row[0].Z) <= Flat
                       && row[i + 1].X - row[i].X >= ShopTestCards.CardSize.X)
                .OverrideFailureMessage($"places at {row[i]} and {row[i + 1]} are not side by side in a row")
                .IsTrue();
        }

        // One flat top: a single collider of the table whose top face is under every place.
        var tops = Solids(table).Where(box => places.All(place => Under(box, place))).ToList();
        AssertThat(tops.Count).OverrideFailureMessage("no one collider is the top under every place").IsEqual(1);

        foreach (var place in places)
        {
            var area = CardArea(place);
            var over = Solids(table).Concat(Faces(table))
                .FirstOrDefault(box => box.End.Y > place.Y + Over && Overlaps(box, area));
            AssertBool(over == default)
                .OverrideFailureMessage($"part of the table, from {over.Position} to {over.End}, is over the place "
                                        + $"at {place}")
                .IsTrue();
        }
    }

    // The floor a card lying on the place covers, in the table's frame (a place lies square to the table).
    private static Rect2 CardArea(Vector3 place) => new(
        new Vector2(place.X - ShopTestCards.CardSize.X / 2f, place.Z - ShopTestCards.CardSize.Z / 2f),
        new Vector2(ShopTestCards.CardSize.X, ShopTestCards.CardSize.Z));

    private static bool Overlaps(Aabb box, Rect2 area) =>
        new Rect2(box.Position.X, box.Position.Z, box.Size.X, box.Size.Z).Intersects(area);

    private static bool Under(Aabb box, Vector3 place) =>
        Mathf.Abs(box.End.Y - place.Y) <= Flat
        && place.X >= box.Position.X && place.X <= box.End.X && place.Z >= box.Position.Z && place.Z <= box.End.Z;

    // The table's own collision boxes and its price tags', in the table's frame.
    private static IEnumerable<Aabb> Solids(CardShelf table)
    {
        var shapes = table.GetChildren().OfType<CollisionShape3D>()
            .Concat(table.Pricings.SelectMany(tag => tag.GetChildren().OfType<CollisionShape3D>()));
        return shapes.Select(shape =>
            table.GlobalTransform.AffineInverse() * shape.GlobalTransform * shape.Shape.GetDebugMesh().GetAabb());
    }

    // The bounds of every triangle a player can see on the table (its model, mats and tags), in the table's frame.
    // The level click targets' highlights and the hidden placeholder are not shown, so they are left out.
    private static IEnumerable<Aabb> Faces(CardShelf table)
    {
        var toTable = table.GlobalTransform.AffineInverse();
        foreach (var mesh in table.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>()
                     .Where(mesh => mesh.IsVisibleInTree() && mesh.Mesh != null))
        {
            var toFrame = toTable * mesh.GlobalTransform;
            var points = mesh.Mesh.GetFaces();
            for (var i = 0; i + 2 < points.Length; i += 3)
            {
                var a = toFrame * points[i];
                yield return new Aabb(a, Vector3.Zero).Expand(toFrame * points[i + 1]).Expand(toFrame * points[i + 2]);
            }
        }
    }
}
