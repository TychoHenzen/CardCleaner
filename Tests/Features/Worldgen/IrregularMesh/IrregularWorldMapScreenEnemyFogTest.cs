using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;
using IrregularMeshNs = CardCleaner.Scripts.Features.Worldgen.IrregularMesh;

namespace CardCleaner.Tests.Features.Worldgen.IrregularMesh;

/// <summary>
/// Enemy sprites must never be drawn above fog that still covers their cell. The session is reset once the map
/// shows, so each test sets the fog itself through the visibility the session would hand it.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class IrregularWorldMapScreenEnemyFogTest
{
    private const int EnemyZIndex = 80;

    private static readonly IMapGenerator Generator = MeshMapGeneratorFixture.Create(4);

    private static readonly CardSignature[] Abilities =
    {
        new(new[] { 0.5f, -0.3f, 0.8f, -0.1f, 0.2f, -0.7f, 0.9f, -0.4f })
    };

    private IrregularMeshNs.IrregularWorldMapScreen _screen = null!;

    [BeforeTest]
    public async Task Setup()
    {
        var session = MeshMapGeneratorFixture.AddScreenSession();

        var viewport = new SubViewport { Name = "Viewport" };
        _screen = new IrregularMeshNs.IrregularWorldMapScreen { Viewport = viewport, FogOfWarEnabled = true };
        _screen.AddChild(viewport);
        AddNode(_screen);
        await ISceneRunner.SyncProcessFrame;

        _screen.Initialize(MeshMapGeneratorFixture.TerrainCards(), Abilities, Generator);
        var timeout = await BoundedWait.Until(() => _screen.IsInitialized, MeshMapGeneratorFixture.MapShows);

        session.ResetSession();
        AssertThat(timeout).OverrideFailureMessage(timeout ?? MeshMapGeneratorFixture.MapShows).IsNull();
        _screen.FogOfWar!.Reset();
    }

    [AfterTest]
    public static void Teardown() => TestServices.Reset();

    private Sprite2D[] EnemySprites() =>
        _screen.GetNode("Viewport").GetChildren().OfType<Sprite2D>().Where(s => s.ZIndex == EnemyZIndex).ToArray();

    private int CellOf(Sprite2D sprite) =>
        Enumerable.Range(0, _screen.MapData!.CellCount).First(i => _screen.MapData.GetCellCenter(i) == sprite.Position);

    private static HashSet<int> Cells(params int[] cellIds) => new(cellIds);

    [TestCase]
    public void EnemiesInHiddenCellsAreNotShownAboveTheFog()
    {
        AssertThat(EnemySprites().Length).IsGreater(0);
        AssertThat(EnemySprites().Count(s => s.Visible)).IsEqual(0);
    }

    [TestCase]
    public void AnEnemyShowsWhileItsCellIsVisible()
    {
        var enemy = EnemySprites()[0];
        var cell = CellOf(enemy);

        _screen.FogOfWar!.UpdateVisibility(Cells(cell), Cells(cell));

        AssertBool(enemy.Visible).IsTrue();
        AssertThat(EnemySprites().Count(s => s.Visible)).IsEqual(1);
    }

    [TestCase]
    public void EnemiesBecomeVisibleWhenTheMapIsRevealed()
    {
        _screen.RevealAll();

        AssertThat(EnemySprites().Count(s => !s.Visible)).IsEqual(0);
    }

    [TestCase]
    public void AnEnemyHidesAgainOnceItsCellIsOnlySeen()
    {
        var enemy = EnemySprites()[0];
        var cell = CellOf(enemy);
        _screen.FogOfWar!.UpdateVisibility(Cells(cell), Cells(cell));

        _screen.FogOfWar.UpdateVisibility(Cells(cell), Cells());

        AssertThat(_screen.FogOfWar.GetFogState(cell)).IsEqual(FogState.Revealed);
        AssertBool(enemy.Visible).IsFalse();
    }

    private float[] FogAlphas()
    {
        var fogMesh = _screen.GetNode<MeshInstance2D>("Viewport/FogRenderer/FogMesh");
        var colors = (Color[])((ArrayMesh)fogMesh.Mesh).SurfaceGetArrays(0)[(int)Mesh.ArrayType.Color];
        return colors.Select(c => c.A).ToArray();
    }

    [TestCase]
    public async Task TheFogRendererPaintsTheHiddenMapAndClearsItOnceTheMapIsRevealed()
    {
        var timeout = await BoundedWait.Until(
            () => _screen.GetNode<MeshInstance2D>("Viewport/FogRenderer/FogMesh").Mesh != null, "the fog mesh");
        AssertThat(timeout).OverrideFailureMessage(timeout ?? "waited").IsNull();
        AssertThat(FogAlphas().Min()).IsGreater(0.5f);

        _screen.RevealAll();
        timeout = await BoundedWait.Until(() => FogAlphas().Max() < 0.01f, "the revealed fog");

        AssertThat(timeout).OverrideFailureMessage(timeout ?? "waited").IsNull();
    }
}
