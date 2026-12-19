using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Shop.Expansion;
using CardCleaner.Scripts.Features.Shop.Furniture;
using CardCleaner.Scripts.Features.Shop.Ordering;
using CardCleaner.Tests.TestUtilities;
using Godot;
using Saveable;

namespace CardCleaner.Tests.Features.Shop.Furniture;

/// <summary>
///     The shop roots, the delivery marker and the furniture save service the save suites share, without the shop
///     scene, and the helpers that read the result.
/// </summary>
public sealed class FurnitureSaveRig
{
    public const string CatalogPath = "res://Data/Shop/Furniture/FurnitureItems.tres";
    private const string OrderCatalogPath = "res://Data/Shop/FurnitureOrderCatalog.tres";
    public const string BoxScenePath = "res://Scenes/Shop/Items/ShelfBox.tscn";
    private const float LotMinX = -8f;
    public const float LotX = -4f;

    private Window _root = null!;
    private Node3D _parent = null!;
    public Node3D FurnitureRoot { get; private set; } = null!;
    public Node3D BoxRoot { get; private set; } = null!;
    public FurnitureSaveService Service { get; private set; } = null!;
    public DeliveryMarker Delivery { get; private set; } = null!;

    /// <summary>Builds the shop roots, the delivery marker and the service under a fresh scene root.</summary>
    public void Build()
    {
        _parent = new Node3D();
        FurnitureRoot = new Node3D { Name = "Furniture" };
        BoxRoot = new Node3D { Name = "Boxes" };
        _parent.AddChild(FurnitureRoot);
        _parent.AddChild(BoxRoot);
        Delivery = new DeliveryMarker { Name = "Delivery" };
        _parent.AddChild(Delivery);
        Service = new FurnitureSaveService
        {
            DeliveryPoint = Delivery,
            Furniture = GD.Load<FurnitureCatalog>(CatalogPath),
            Boxes = GD.Load<OrderCatalog>(OrderCatalogPath),
            FurnitureRoot = FurnitureRoot,
            BoxRoot = BoxRoot,
        };
        _parent.AddChild(Service);
        AddNode(_parent);
        _root = _parent.GetTree().Root;
        UseExpansion(new FakeExpansion());
    }

    public void UseExpansion(FakeExpansion? expansion)
    {
        TestServices.Reset();
        if (expansion != null)
            TestServices.Container.RegisterSingleton<IShopExpansion>(expansion);
        TestServices.Inject(Service);
    }

    /// <summary>Frees the parent, and the service and both roots with it.</summary>
    public void Dispose()
    {
        // Freeing the parent frees the service and both roots with it.
        _root.RemoveChild(_parent);
        _parent.Free();
    }


    // Exactly one box, of the item, standing on a cell of the delivery marker's grid (the marker is at the origin).
    public void AssertBoxOnDeliveryArea(string id)
    {
        var boxes = BoxRoot.GetChildren().OfType<FurnitureBox>().ToList();
        AssertInt(boxes.Count).IsEqual(1);
        AssertString(boxes[0].Item!.Id).IsEqual(id);
        var at = boxes[0].GlobalPosition;
        AssertBool(Enumerable.Range(0, 6).Select(DefaultDeliveryGrid.SlotOffset)
                .Any(cell => Mathf.Abs(cell.X - at.X) < 0.01f && Mathf.Abs(cell.Z - at.Z) < 0.01f))
            .OverrideFailureMessage($"the box stands at {at}, on no delivery cell").IsTrue();
    }

    // The one restored box and the one standing piece share no floor, seen from above.
    public void AssertTheBoxStaysClearOfThePiece()
    {
        var piece = FurnitureRoot.GetChildren().OfType<PlacedFurniture>().Single();
        var box = BoxRoot.GetChildren().OfType<FurnitureBox>().Single();
        var solid = box.GetNode<CollisionShape3D>("CollisionShape3D");
        var size = ((BoxShape3D)solid.Shape).Size;
        var at = solid.GlobalPosition;
        var floor = new FurnitureRect(
            at.X - size.X / 2f, at.Z - size.Z / 2f, at.X + size.X / 2f, at.Z + size.Z / 2f);
        AssertBool(floor.Overlaps(piece.Rect))
            .OverrideFailureMessage($"the box at {at} overlaps the piece at {piece.GlobalPosition}")
            .IsFalse();
    }

    /// <summary>Loads the save with the log recorded, and returns how many errors the load logged.</summary>
    public int LoadLogged(NodeSave save)
    {
        var sink = new RecordingLog();
        var previous = ILog.Sink;
        try
        {
            ILog.Sink = sink;
            Service.Load(save);
            return sink.Errors.Count;
        }
        finally
        {
            ILog.Sink = previous;
        }
    }

    public static NodeSave SaveWith(params FurnitureRecord[] records)
    {
        var save = new NodeSave();
        save.SetOrAddProperty(FurnitureSaveService.RecordsKey, FurnitureSaveCodec.Encode(records));
        return save;
    }

    public PlacedFurniture Place(float x, float z, int turns, string? name = null)
    {
        var item = GD.Load<FurnitureCatalog>(CatalogPath).Find("shelf_unit")!;
        var placed = PlacedFurniture.Create(item, new FurniturePose(x, z, turns))!;
        placed.StandUnder(FurnitureRoot, name);
        return placed;
    }

    public List<string> PlacedNames() =>
        FurnitureRoot.GetChildren().OfType<PlacedFurniture>().Select(p => p.Name.ToString()).ToList();

    public void ClearPlaced()
    {
        foreach (var placed in FurnitureRoot.GetChildren().OfType<PlacedFurniture>().ToList())
        {
            FurnitureRoot.RemoveChild(placed);
            placed.Free();
        }
    }

    public List<FurniturePose> PlacedPoses() =>
        FurnitureRoot.GetChildren().OfType<PlacedFurniture>().Select(p => p.Pose).ToList();

    public sealed class FakeExpansion : IShopExpansion
    {
        public FakeExpansion(bool owned = false)
        {
            var lot = new ExpansionLot("lot_test", 1, 100, "lot_test", 10, 1, "Test lot", LotMinX);
            Plan = new ExpansionPlan([lot], owned ? new HashSet<string> { lot.Id } : new HashSet<string>());
        }

        public ExpansionPlan Plan { get; }

        public event Action<string>? Opened
        {
            add { }
            remove { }
        }

        public int ExtraCustomersPerDay => 0;

        public PurchaseOutcome TryBuy(string lotId) => PurchaseOutcome.Unknown;
    }
}
