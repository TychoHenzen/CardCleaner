using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Worldgen.Pipeline;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh;

/// <summary>The terrain of an irregular mesh: its map data in the shared cell size, waiting for a placement.</summary>
internal sealed class MeshMapTerrain : IMapTerrain
{
    private readonly IIrregularMesh _mesh;
    private readonly IrregularMeshMapData _data;

    public MeshMapTerrain(IIrregularMesh mesh)
    {
        _mesh = mesh;
        _data = new IrregularMeshMapData(mesh) { WorldScale = MapPopulation.CellWorldSize };
    }

    /// <inheritdoc />
    public IMapData MapData => _data;

    /// <inheritdoc />
    public IGeneratedMap Populate(MapPlacement placement)
    {
        _data.SetPlayerStart(placement.PlayerStartCell);
        foreach (var enemyCell in placement.EnemyCells)
            _data.AddEnemySpawn(enemyCell);

        return new IrregularGeneratedMap(_mesh, _data, MapPopulation.CellWorldSize, _data.RemoveEnemySpawn);
    }
}
