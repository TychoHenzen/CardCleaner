using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using CardCleaner.Scripts.Features.Shop.Building;
using CardCleaner.Tests.TestUtilities;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// The workshop is a graybox warehouse inside the shop scene, far from the shop interior. Its central cabinet
/// room holds the arcade cabinet, two card holders joined to it by visible wires, and a credit card seated in
/// one holder.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopWorkshopSceneTest
{
    private const float WireTouchTolerance = 0.12f;
    private const float MinimumDistanceFromShop = 30f;
    private const float CabinetRoomHalfWidth = 5.8f;

    private WorkshopSceneRig _rig = null!;

    [BeforeTest]
    public async Task Setup()
    {
        _rig = await WorkshopSceneRig.Create();
    }

    [AfterTest]
    public static void Teardown()
    {
        TestServices.Reset();
    }

    [TestCase]
    public void EntryMarkerStandsAboveTheFloorInsideTheCabinetRoom()
    {
        AssertThat(_rig.Workshop.GetNodeOrNull<CollisionShape3D>("WorkshopGrid/Floor/CollisionShape3D")).IsNotNull();
        AssertThat(_rig.Workshop.GetNodeOrNull<CollisionShape3D>("WorkshopGrid/Ceiling/CollisionShape3D")).IsNotNull();

        // The arcade lies below the street, so the entry is measured from the arcade's own floor.
        AssertBool(_rig.Entry.GlobalPosition.Y > _rig.Workshop.GlobalPosition.Y).IsTrue();
        AssertBool(IsInsideRoom(_rig.Entry.GlobalPosition)).IsTrue();
    }

    [TestCase]
    public void RoomSitsFarFromTheShopInteriorSoItCannotBeSeenFromIt()
    {
        var spawn = _rig.Shop.GetNode<Node3D>("Player").GlobalPosition;
        var backoffice = _rig.Shop.GetNode<Node3D>("World/Markers/PcLocation").GlobalPosition;

        AssertBool(_rig.Entry.GlobalPosition.DistanceTo(spawn) > MinimumDistanceFromShop).IsTrue();
        AssertBool(_rig.Entry.GlobalPosition.DistanceTo(backoffice) > MinimumDistanceFromShop).IsTrue();
    }

    [TestCase]
    public void CabinetHoldersAndButtonStandInsideTheRoom()
    {
        foreach (var part in new Node3D[] { _rig.Cabinet, _rig.DeckHolder, _rig.CardHolder, _rig.Button })
            AssertBool(IsInsideRoom(part.GlobalPosition)).IsTrue();
    }

    [TestCase]
    public void EachHolderIsJoinedToTheCabinetByAVisibleWire()
    {
        foreach (var (holder, prefix) in new[] { (_rig.DeckHolder, "Deck"), (_rig.CardHolder, "Card") })
        {
            var chain = WireMeshes(prefix).Select(WorldBounds).ToList();

            AssertBool(chain.Count > 0).IsTrue();
            AssertBool(chain.TrueForAll(bounds => bounds.Size.Length() > 0f)).IsTrue();
            AssertBool(WireMeshes(prefix)
                .All(wire => wire.IsVisibleInTree() && wire.Mesh.SurfaceGetMaterial(0) != null)).IsTrue();
            AssertBool(chain.Exists(bounds => TouchesHolder(bounds, holder.GlobalPosition))).IsTrue();
            AssertBool(chain.Exists(TouchesCabinetFront)).IsTrue();
            AssertBool(ChainIsConnected(chain)).IsTrue();
        }
    }

    [TestCase]
    public void CreditCardEndsUpSeatedInTheDeckHolderOnly()
    {
        AssertBool(_rig.DeckHolder.HasCards).IsTrue();
        AssertThat(_rig.DeckHolder.Cards.Count).IsEqual(1);
        AssertBool(_rig.CardHolder.HasCards).IsFalse();
    }

    [TestCase]
    public void WorkshopArtUsesExistingPackMeshesWithPlaceholderFallbacks()
    {
        var slots = new List<ShopArtSlot>();
        CollectArtSlots(_rig.Workshop, slots);

        AssertBool(slots.Exists(s => s.ArtPath.Contains("ArcadeMachine"))).IsTrue();
        AssertBool(slots.Exists(s => s.ArtPath.Contains("Archway"))).IsTrue();
        foreach (var slot in slots)
        {
            AssertBool(slot.ArtPath.StartsWith(SyntyAssets.Root)).IsTrue();
            AssertBool(SyntyAssets.Exists(slot.ArtPath[SyntyAssets.Root.Length..])).IsTrue();
            AssertThat(slot.Placeholder).IsNotNull();
            AssertBool(slot.ArtLoaded || slot.Placeholder!.Visible).IsTrue();
        }
    }

    private IEnumerable<MeshInstance3D> WireMeshes(string prefix) =>
        _rig.Workshop.GetNode("Cabinet/Assembly/Wires").GetChildren()
            .OfType<MeshInstance3D>()
            .Where(wire => wire.Name.ToString().StartsWith(prefix));

    // The cabinet room is the square inside its walls, centred on the workshop origin.
    private bool IsInsideRoom(Vector3 position)
    {
        var local = position - _rig.Workshop.GlobalPosition;
        return Mathf.Abs(local.X) < CabinetRoomHalfWidth && Mathf.Abs(local.Z) < CabinetRoomHalfWidth;
    }

    private static Aabb WorldBounds(MeshInstance3D mesh) => mesh.GlobalTransform * mesh.Mesh.GetAabb();

    private static bool TouchesHolder(Aabb wire, Vector3 holder) =>
        Mathf.Abs(wire.GetCenter().X - holder.X) <= WireTouchTolerance
        && wire.Position.Z <= holder.Z + WireTouchTolerance
        && wire.End.Z >= holder.Z - WireTouchTolerance - 0.5f;

    private bool TouchesCabinetFront(Aabb wire)
    {
        var shape = _rig.Cabinet.GetNode<CollisionShape3D>("CollisionShape3D");
        var front = shape.GlobalPosition.Z + ((BoxShape3D)shape.Shape).Size.Z / 2f;
        return Mathf.Abs(wire.Position.Z - front) <= WireTouchTolerance;
    }

    private static bool ChainIsConnected(List<Aabb> chain)
    {
        var reached = new List<Aabb> { chain[0] };
        var pending = chain.Skip(1).ToList();
        var progress = true;
        while (progress && pending.Count > 0)
        {
            progress = false;
            foreach (var wire in pending.ToList()
                .Where(w => reached.Exists(r => r.Grow(WireTouchTolerance).Intersects(w))))
            {
                reached.Add(wire);
                pending.Remove(wire);
                progress = true;
            }
        }

        return pending.Count == 0;
    }

    private static void CollectArtSlots(Node node, List<ShopArtSlot> slots)
    {
        if (node is ShopArtSlot slot)
            slots.Add(slot);

        foreach (var child in node.GetChildren())
            CollectArtSlots(child, slots);
    }
}
