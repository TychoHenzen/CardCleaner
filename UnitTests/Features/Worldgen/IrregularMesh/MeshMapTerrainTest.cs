using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh;
using CardCleaner.Scripts.Features.Worldgen.Pipeline;
using IrregularMeshNs = CardCleaner.Scripts.Features.Worldgen.IrregularMesh;

namespace CardCleaner.Tests.Features.Worldgen.IrregularMesh;

[TestSuite]
public class MeshMapTerrainTest
{
    private const int MeshRings = 20;

    [TestCase]
    public static void PopulatePlacesWhereMapPopulationDoes()
    {
        var mesh = CreateMesh();
        var terrain = new MeshMapTerrain(mesh);

        var map = MapPipeline.Populate(terrain, RandomSources.Create(7UL));
        var expected = MapPopulation.Place(new MeshMapTerrain(mesh).MapData, RandomSources.Create(7UL));

        var data = map.GetMapData();
        AssertThat(data.PlayerStartCell).IsEqual(expected.PlayerStartCell);
        AssertThat(string.Join(",", data.EnemySpawnCells)).IsEqual(string.Join(",", expected.EnemyCells));
        AssertThat(((IMeshGeneratedMap)map).WorldScale).IsEqual(MapPopulation.CellWorldSize);
        AssertThat(((IrregularMeshMapData)terrain.MapData).WorldScale).IsEqual(MapPopulation.CellWorldSize);
    }

    [TestCase]
    public static void RemoveEnemyAtRemovesOnce()
    {
        var map = MapPipeline.Populate(new MeshMapTerrain(CreateMesh()), RandomSources.Create(7UL));
        var enemies = map.EnemyCount;
        var cell = map.GetMapData().EnemySpawnCells[0];

        AssertBool(map.RemoveEnemyAt(cell)).IsTrue();
        AssertBool(map.RemoveEnemyAt(cell)).IsFalse();
        AssertThat(map.EnemyCount).IsEqual(enemies - 1);
    }

    private static IrregularMeshNs.IrregularMesh CreateMesh()
    {
        var mesh = IrregularMeshNs.MeshGenerator.Generate(new IrregularMeshNs.MeshGenerator.GenerationConfig
        {
            Rings = MeshRings,
            Seed = 11,
            RelaxationIterations = 0
        });
        foreach (var vertex in mesh.Vertices)
            vertex.TerrainType = 1;
        mesh.UpdateAllCachedProperties();
        return mesh;
    }
}
