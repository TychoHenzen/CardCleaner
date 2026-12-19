using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Card.Models;
using Godot;
using CardCleaner.Scripts.Features.Shop.Furniture;
using CardCleaner.Scripts.Features.Shop.Shelves;
using CardCleaner.Tests.TestUtilities;

namespace CardCleaner.Tests.Features.Shop.Furniture;

/// <summary>
///     The wiring of the furniture nodes: the placed piece, the box that starts a placement, and the ghost that
///     shows it. Their decisions are tested in the unit tier (PlacementRulesTest, FurnitureBoxRulesTest).
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class FurnitureNodesTest
{
    private const float Tolerance = 0.001f;
    private const string CatalogPath = "res://Data/Shop/Furniture/FurnitureItems.tres";
    private const string ShelfBoxPath = "res://Scenes/Shop/Items/ShelfBox.tscn";
    private const string BareBoxPath = "res://Scenes/Shop/Items/FurnitureBox.tscn";
    private const uint InteractableLayerBit = 4;

    private static readonly FurniturePose Pose = new(8f, 6f, 1);

    private FurnitureItem _shelf = null!;
    private FakePlacement _placement = null!;

    [BeforeTest]
    public void Setup()
    {
        var catalog = ResourceLoader.Load<FurnitureCatalog>(CatalogPath);
        _shelf = catalog!.Find("shelf_unit")!;
        TestServices.Reset();
        _placement = new FakePlacement();
        TestServices.Container.RegisterSingleton<IFurniturePlacement>(_placement);
    }

    [AfterTest]
    public static void TearDown() => TestServices.Reset();

    [TestCase]
    public void Create_BuildsAStaticBodyWithTheItemBox()
    {
        var placed = PlacedFurniture.Create(_shelf, new FurniturePose(8f, 6f, 0));
        AssertBool(placed != null).IsTrue();
        AddNode(placed!);

        AssertBool(placed is StaticBody3D).IsTrue();
        AssertInt((int)placed!.CollisionLayer).IsEqual(1);
        AssertInt((int)placed.CollisionMask).IsEqual(0);

        var shape = placed.GetChildren().OfType<CollisionShape3D>().Single();
        var box = (BoxShape3D)shape.Shape;
        AssertBool(MathF.Abs(box.Size.X - _shelf.Width) <= Tolerance).IsTrue();
        AssertBool(MathF.Abs(box.Size.Y - _shelf.Height) <= Tolerance).IsTrue();
        AssertBool(MathF.Abs(box.Size.Z - _shelf.Depth) <= Tolerance).IsTrue();
        AssertBool(MathF.Abs(shape.Position.Y - _shelf.Height / 2f) <= Tolerance).IsTrue();

        var content = placed.GetNode<Node3D>(PlacedFurniture.ContentName);
        AssertBool(content is CardShelf).IsTrue();
        AssertBool(((RigidBody3D)content).Freeze).IsTrue();
    }

    [TestCase]
    public void Place_SetsPositionAndYaw()
    {
        var placed = PlacedFurniture.Create(_shelf, new FurniturePose(0f, 0f, 0));
        AssertBool(placed != null).IsTrue();
        AddNode(placed!);

        placed!.Place(Pose);

        AssertBool(MathF.Abs(placed.Position.X - 8f) <= Tolerance).IsTrue();
        AssertBool(MathF.Abs(placed.Position.Y) <= Tolerance).IsTrue();
        AssertBool(MathF.Abs(placed.Position.Z - 6f) <= Tolerance).IsTrue();
        AssertBool(MathF.Abs(placed.Rotation.Y - Mathf.Pi / 2f) <= Tolerance).IsTrue();
        AssertBool(placed.Pose == Pose).IsTrue();
        AssertBool(placed.Rect == FurniturePlacementModel.RectOf(_shelf.Footprint, Pose)).IsTrue();
    }

    [TestCase]
    public static void Create_ReturnsNullWithoutAScene()
    {
        var item = new FurnitureItem { Id = "no_scene", Width = 1f, Depth = 1f, Height = 1f, Scene = null };

        var placed = PlacedFurniture.Create(item, Pose);

        AssertBool(placed == null).IsTrue();
    }

    [TestCase]
    public void CanPickUp_IsTrueForAnEmptyShelfAndFalseWhenStockIsHeld()
    {
        var placed = PlacedFurniture.Create(_shelf, Pose);
        AssertBool(placed != null).IsTrue();
        AddNode(placed!);

        AssertBool(placed!.CanPickUp).IsTrue();

        var slot = placed.GetNode<CardShelf>(PlacedFurniture.ContentName).Slots.First();
        var card = AddNode(ShopTestCards.Create(new CardSignature()));
        AssertBool(slot.TryLock(card)).IsTrue();
        AssertBool(placed.CanPickUp).IsFalse();

        slot.ReleaseCard(card);
        AssertBool(placed.CanPickUp).IsTrue();
    }

    [TestCase]
    public void SetCarried_HidesThePieceAndTakesItOutOfThePhysicsSpace()
    {
        var placed = PlacedFurniture.Create(_shelf, Pose);
        AddNode(placed!);

        var content = placed!.GetNode<CollisionObject3D>(PlacedFurniture.ContentName);

        placed.SetCarried(true);
        AssertBool(placed.IsCarried && !placed.Visible).IsTrue();
        AssertInt((int)placed.CollisionLayer).IsEqual(0);
        // The shelf's own body leaves the physics space with the wrapper.
        AssertBool(PhysicsServer3D.BodyGetSpace(content.GetRid()).IsValid).IsFalse();

        placed.SetCarried(false);
        AssertBool(!placed.IsCarried && placed.Visible).IsTrue();
        AssertInt((int)placed.CollisionLayer).IsEqual(1);
        AssertBool(PhysicsServer3D.BodyGetSpace(content.GetRid()).IsValid).IsTrue();
    }

    [TestCase]
    public void Interact_StartsPlacementWithTheBox()
    {
        var box = BuildBox(ShelfBoxPath);

        box.Interact();

        AssertInt(_placement.Boxes.Count).IsEqual(1);
        AssertBool(ReferenceEquals(_placement.Boxes[0], box)).IsTrue();
        AssertString(box.Item!.Id).IsEqual("shelf_unit");
    }

    [TestCase]
    public void CanInteract_IsFalseWhilePlacementIsActive()
    {
        var box = BuildBox(ShelfBoxPath);
        _placement.IsActive = true;

        AssertBool(box.CanInteract).IsFalse();
        box.Interact();

        AssertInt(_placement.Boxes.Count).IsEqual(0);
    }

    [TestCase]
    public static void CanInteract_IsFalseWithoutAnItem()
    {
        var box = BuildBox(BareBoxPath);

        AssertBool(box.Item == null).IsTrue();
        AssertBool(box.CanInteract).IsFalse();
    }

    [TestCase]
    public static void BoxJoinsTheFurnitureBoxesGroupAndTheInteractableLayer()
    {
        var box = BuildBox(ShelfBoxPath);

        AssertBool(box.IsInGroup(FurnitureBox.GroupName)).IsTrue();
        AssertBool((box.CollisionLayer & InteractableLayerBit) == InteractableLayerBit).IsTrue();
    }

    private static FurnitureBox BuildBox(string scenePath)
    {
        var box = ResourceLoader.Load<PackedScene>(scenePath).Instantiate<FurnitureBox>();
        TestServices.Inject(box);
        AddNode(box);
        TestServices.ExecutePendingCallbacks();
        return box;
    }

    private sealed class FakePlacement : IFurniturePlacement
    {
        public bool IsActive { get; set; }

        public List<FurnitureBox> Boxes { get; } = new();

        public bool Begin(FurnitureBox box)
        {
            if (IsActive)
                return false;
            Boxes.Add(box);
            return true;
        }
    }

    [TestCase]
    public void TheGhostShowsTheRulesTintAndTheYawOfThePose()
    {
        var ghost = new FurnitureGhost();
        ghost.Configure(new FurnitureFootprint(2.13f, 1.0f), 1.07f);
        AddNode(ghost);

        ghost.Show(new FurniturePose(8f, 6f, 1), true);
        var valid = PlacementRules.GhostTintOf(true);
        AssertBool(ghost.Tint == new Color(valid.R, valid.G, valid.B, valid.A)).IsTrue();
        AssertBool(MathF.Abs(ghost.Rotation.Y - Mathf.Pi / 2f) <= Tolerance).IsTrue();

        ghost.Show(new FurniturePose(8f, 6f, 0), false);
        var invalid = PlacementRules.GhostTintOf(false);
        AssertBool(ghost.Tint == new Color(invalid.R, invalid.G, invalid.B, invalid.A)).IsTrue();
    }

    [TestCase]
    public void TheGhostHasNoCollisionAndJoinsNoGroup()
    {
        var ghost = new FurnitureGhost();
        ghost.Configure(new FurnitureFootprint(2.13f, 1.0f), 1.07f);
        AddNode(ghost);

        AssertBool(HasCollisionDescendant(ghost)).IsFalse();
        AssertBool(ghost.IsInGroup("sales_shelves")).IsFalse();
        AssertBool(ghost.IsInGroup("storage_racks")).IsFalse();
        AssertBool(ghost.IsInGroup("shop_navigation")).IsFalse();
    }

    private static bool HasCollisionDescendant(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            if (child is CollisionObject3D || HasCollisionDescendant(child))
                return true;
        }

        return false;
    }
}
