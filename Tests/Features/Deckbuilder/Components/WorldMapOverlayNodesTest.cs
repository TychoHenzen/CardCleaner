using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Components;
using CardCleaner.Scripts.Features.Deckbuilder.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Deckbuilder.Components;

/// <summary>
/// The wiring between the world map's nodes and the plain classes that decide what they draw: the biome overlay puts
/// one sprite on each cell that BiomeOverlayPlan tints, the fog manager follows the state FogGrid keeps, the combat UI
/// and its visualization write what CombatHealthSheet and the mock combat say, the enemy sprites and the path overlay
/// land where TileGeometry and the path paint say, the screen setup builds the quad ScreenQuad describes and the
/// non-terrain renderer fills the layers NonTerrainTilePlan picks. The decisions themselves are tested in UnitTests.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class WorldMapOverlayNodesTest
{
    private const int TileSize = 16;

    [TestCase]
    public static void TheBiomeOverlayDrawsASpriteAtTheCentreOfEachTintedCellOnly()
    {
        var parent = AutoFree(new Node2D())!;
        var overlay = new WorldMapBiomeOverlay(parent, TileSize);
        var biomes = new[,] { { "tundra", "water" }, { "plains", "cave" } };

        overlay.Render(MapOf(biomes));

        var tinted = parent.GetChildren().OfType<Sprite2D>().Select(sprite => sprite.Position).ToArray();
        AssertThat(tinted.Length).IsEqual(2);
        AssertThat(tinted).Contains(new Vector2(TileSize / 2, TileSize / 2));
        AssertThat(tinted).Contains(new Vector2(TileSize / 2, TileSize + TileSize / 2));
    }

    [TestCase]
    public static async Task ClearingTheBiomeOverlayFreesItsSprites()
    {
        var parent = AutoFree(new Node2D())!;
        var overlay = new WorldMapBiomeOverlay(parent, TileSize);
        overlay.Render(MapOf(new[,] { { "tundra", "plains" } }));

        var sprites = parent.GetChildren().OfType<Sprite2D>().ToArray();

        overlay.Clear();

        AssertThat(sprites.Length).IsEqual(2);
        AssertThat(sprites.All(sprite => sprite.IsQueuedForDeletion())).IsTrue();
        await BoundedWait.ForQueuedFrees();
    }

    [TestCase]
    public static void TheFogManagerCoversEveryCellWithASpriteThatFollowsTheFogState()
    {
        var parent = AutoFree(new Node2D())!;
        var fog = new WorldMapFogManager(parent, TileSize);
        var changes = new List<int>();
        fog.VisibilityChanged += cells => changes.AddRange(cells);

        fog.Initialize(new Vector2I(2, 2));
        fog.UpdateVisibility(new HashSet<int> { 0, 1 }, new HashSet<int> { 1 });

        var opacities = parent.GetChildren().OfType<Sprite2D>().Select(sprite => sprite.Modulate.A).ToArray();
        AssertThat(fog.SpriteCount).IsEqual(4);
        AssertThat(opacities).ContainsExactly(0.5f, 0f, 0.9f, 0.9f);
        AssertThat(parent.GetChildren().OfType<Sprite2D>().Last().Position)
            .IsEqual(new Vector2(TileSize + TileSize / 2, TileSize + TileSize / 2));
        AssertThat(fog.GetFogState(1)).IsEqual(FogState.Visible);
        AssertThat(changes.OrderBy(cell => cell).ToArray()).ContainsExactly(0, 1);
    }

    [TestCase]
    public static void RevealingAllClearsTheFogAndResettingPutsItBack()
    {
        var parent = AutoFree(new Node2D())!;
        var fog = new WorldMapFogManager(parent, TileSize);
        fog.Initialize(new Vector2I(2, 1));

        fog.RevealAll();
        var revealed = parent.GetChildren().OfType<Sprite2D>().Select(sprite => sprite.Modulate.A).ToArray();
        fog.Reset();
        var covered = parent.GetChildren().OfType<Sprite2D>().Select(sprite => sprite.Modulate.A).ToArray();

        AssertThat(revealed).ContainsExactly(0f, 0f);
        AssertThat(covered).ContainsExactly(0.9f, 0.9f);
        AssertThat(fog.SeenCells.Count).IsEqual(0);
    }

    [TestCase]
    public static void TheCombatUiShowsAndHidesItsControlAndWritesTheHealthSheetsNumbersAndTexts()
    {
        var root = CombatUiNodes();
        var ui = new WorldMapCombatUI(root);

        ui.Hide();
        var hidden = !root.Visible;
        ui.Show();
        ui.UpdateHealth(30, 60, 5, 20);
        ui.UpdateAction("The player strikes");

        AssertThat(hidden).IsTrue();
        AssertThat(root.Visible).IsTrue();
        AssertThat(root.GetNode<ProgressBar>("PlayerHealthBar").Value).IsEqual(CombatHealthSheet.BarValue(30, 60));
        AssertThat(root.GetNode<ProgressBar>("EnemyHealthBar").Value).IsEqual(CombatHealthSheet.BarValue(5, 20));
        AssertThat(root.GetNode<Label>("PlayerHealthLabel").Text).IsEqual(CombatHealthSheet.PlayerText(30, 60));
        AssertThat(root.GetNode<Label>("EnemyHealthLabel").Text).IsEqual(CombatHealthSheet.EnemyText(5, 20));
        AssertThat(root.GetNode<Label>("ActionLabel").Text).IsEqual("The player strikes");
    }

    [TestCase]
    public static async Task TheCombatVisualizationPlaysRoundsOnTheCombatUiUntilOneSideIsOut()
    {
        var root = CombatUiNodes();
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(root);
        root.GetNode<Label>("ActionLabel").Text = "before";
        bool? playerWon = null;

        new CombatVisualization(root, new WorldMapCombatUI(root), won => playerWon = won).Start();
        using (FastClock.Start())
        {
            await BoundedWait.Expect(() => playerWon != null, "the mock combat to end");
        }

        var loserLabel = root.GetNode<Label>(playerWon == true ? "EnemyHealthLabel" : "PlayerHealthLabel");
        var loserBar = root.GetNode<ProgressBar>(playerWon == true ? "EnemyHealthBar" : "PlayerHealthBar");
        AssertThat(loserLabel.Text).Contains(": 0/");
        AssertThat(loserBar.Value).IsEqual(0.0);
        AssertThat(root.GetNode<Label>("ActionLabel").Text).IsNotEqual("before");
        await BoundedWait.ForQueuedFrees();
        AssertThat(root.GetChildren().OfType<Timer>().Count()).IsEqual(0);
    }

    [TestCase]
    public static async Task TheEnemySpriteLayerPutsAMarkerOnEachEnemyCellAndFreesTheOnesItRemoves()
    {
        var viewport = AutoFree(new SubViewport())!;
        var layer = new EnemySpriteLayer(viewport);

        layer.Create([new Vector2I(1, 2), new Vector2I(3, 4)], TileSize);
        var sprites = viewport.GetChildren().OfType<Sprite2D>().ToArray();
        layer.RemoveAt(new Vector2I(1, 2), TileSize);
        var afterRemove = sprites.Select(sprite => sprite.IsQueuedForDeletion()).ToArray();
        layer.Clear();

        AssertThat(sprites.Select(sprite => sprite.Position).ToArray()).ContainsExactly(
            TileGeometry.CellCenter(new Vector2I(1, 2), TileSize),
            TileGeometry.CellCenter(new Vector2I(3, 4), TileSize));
        var markerSize = new Vector2(TileSize, TileSize);
        AssertThat(sprites.All(sprite => sprite.ZIndex == 200 && sprite.Texture.GetSize() == markerSize)).IsTrue();
        AssertThat(afterRemove).ContainsExactly(true, false);
        AssertThat(sprites.All(sprite => sprite.IsQueuedForDeletion())).IsTrue();
        await BoundedWait.ForQueuedFrees();
    }

    [TestCase]
    public static void ThePathOverlayPaintsThePathAndTargetCellsAndErasesTheOnesTheNextPathDrops()
    {
        var layer = AutoFree(new TileMapLayer())!;
        var terrain = new WorldMapTerrainRenderer(
            null, null, null, null, null, TerrainTransitions.Create(GameTransitionResolver.Shared, null));
        var overlay = new PathDebugOverlay();
        var path = terrain.GetTileRenderInfo(PathPaints.PathTileId);
        var target = terrain.GetTileRenderInfo(PathPaints.TargetTileId);

        overlay.Show(layer, terrain, [new Vector2I(1, 1), new Vector2I(2, 1)], new Vector2I(3, 1));
        var painted = new[] { new Vector2I(1, 1), new Vector2I(2, 1), new Vector2I(3, 1) }
            .Select(cell => (layer.GetCellSourceId(cell), layer.GetCellAtlasCoords(cell))).ToArray();
        overlay.Show(layer, terrain, [new Vector2I(2, 1)], null);

        AssertThat(painted).ContainsExactly(
            (path.SourceId, path.AtlasCoords),
            (path.SourceId, path.AtlasCoords),
            (target.SourceId, target.AtlasCoords));
        AssertThat(layer.GetCellSourceId(new Vector2I(2, 1))).IsEqual(path.SourceId);
        AssertThat(layer.GetCellSourceId(new Vector2I(1, 1))).IsEqual(-1);
        AssertThat(layer.GetCellSourceId(new Vector2I(3, 1))).IsEqual(-1);
    }

    [TestCase]
    public static void TheScreenSetupBuildsTheQuadAndTheUnshadedMaterialThatShowTheViewport()
    {
        var screen = AutoFree(new MeshInstance3D())!;
        var viewport = AutoFree(new SubViewport())!;

        ViewportScreenSetup.SetupScreenMesh(screen, 2f, 1f);
        ViewportScreenSetup.SetupScreenMaterial(viewport, screen);

        var vertices = screen.Mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var material = screen.MaterialOverride as StandardMaterial3D;
        AssertThat(vertices).ContainsExactly(ScreenQuad.Vertices(2f, 1f));
        AssertThat(material).IsNotNull();
        AssertThat(material!.AlbedoTexture).IsSame(viewport.GetTexture());
        AssertThat(material.ShadingMode).IsEqual(BaseMaterial3D.ShadingModeEnum.Unshaded);
        AssertThat(material.CullMode).IsEqual(BaseMaterial3D.CullModeEnum.Disabled);
    }

    [TestCase]
    public static void TheNonTerrainRendererFillsOnlyTheLayerEachTileBelongsToAndResetsTheLayerPositions()
    {
        var decoration = AutoFree(new TileMapLayer())!;
        var structure = AutoFree(new TileMapLayer { Position = new Vector2(9, 9) })!;
        var effect = AutoFree(new TileMapLayer())!;
        var registry = Substitute.For<ITileRegistry>();
        registry.GetTile("tower").Returns(new TileDefinition(
            "tower", "Tower", TilePassability.Solid, new Vector2I(6, 7),
            new TileDefinitionOptions { SourceId = 5, Layer = TileLayer.Structure, Size = new Vector2I(2, 1) }));
        var map = MapOf(new[,] { { "tower", "grass", "grass" } });
        map.GetTileId(Arg.Any<Vector2I>()).Returns(call => call.Arg<Vector2I>().X == 0 ? "tower" : "grass");

        new NonTerrainTileRenderer(decoration, structure, effect, new TileRenderInfoResolver(registry)).Render(map);

        AssertThat(structure.GetUsedCells().OrderBy(cell => cell.X).ToArray())
            .ContainsExactly(new Vector2I(0, 0), new Vector2I(1, 0));
        AssertThat(structure.GetCellSourceId(new Vector2I(1, 0))).IsEqual(5);
        AssertThat(structure.GetCellAtlasCoords(new Vector2I(1, 0))).IsEqual(new Vector2I(7, 7));
        AssertThat(decoration.GetUsedCells().Count + effect.GetUsedCells().Count).IsEqual(0);
        AssertThat(structure.Position).IsEqual(Vector2.Zero);
    }

    private static Control CombatUiNodes()
    {
        var root = AutoFree(new Control())!;
        foreach (var name in new[] { "PlayerHealthBar", "EnemyHealthBar" })
            root.AddChild(new ProgressBar { Name = name });
        foreach (var name in new[] { "PlayerHealthLabel", "EnemyHealthLabel", "ActionLabel" })
            root.AddChild(new Label { Name = name });
        return root;
    }

    private static IGridMap MapOf(string[,] biomes)
    {
        var map = Substitute.For<IGridMap>();
        map.Size.Returns(new Vector2I(biomes.GetLength(1), biomes.GetLength(0)));
        map.BiomeMap.Returns(biomes);
        map.GetBiomeAt(Arg.Any<Vector2I>()).Returns(call =>
        {
            var cell = call.Arg<Vector2I>();
            return biomes[cell.Y, cell.X];
        });
        return map;
    }
}
