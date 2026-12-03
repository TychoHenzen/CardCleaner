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
    private const ulong Seed = 7UL;

    [TestCase]
    public static void PopulatePlacesWhereMapPopulationDoes()
    {
        var map = (IMeshGeneratedMap)MapPipeline.Populate(CreateTerrain(), RandomSources.Create(Seed));
        var expected = MapPopulation.Place(CreateTerrain().MapData, RandomSources.Create(Seed));

        var data = map.GetMapData();
        AssertThat(data.PlayerStartCell).IsEqual(expected.PlayerStartCell);
        AssertThat(string.Join(",", data.EnemySpawnCells)).IsEqual(string.Join(",", expected.EnemyCells));
        AssertThat(map.WorldScale).IsEqual(MapPopulation.CellWorldSize);
        AssertThat(((IrregularMeshMapData)data).WorldScale).IsEqual(MapPopulation.CellWorldSize);
    }

    [TestCase]
    public static void RemoveEnemyAtRemovesOnce()
    {
        var map = MapPipeline.Populate(CreateTerrain(), RandomSources.Create(Seed));
        var enemy = map.GetMapData().EnemySpawnCells[0];
        var before = map.EnemyCount;

        AssertBool(map.RemoveEnemyAt(enemy)).IsTrue();
        AssertBool(map.RemoveEnemyAt(enemy)).IsFalse();
        AssertThat(map.EnemyCount).IsEqual(before - 1);
    }

    private static IMapTerrain CreateTerrain() => MeshMapTerrain.Create(CreateMesh());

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
