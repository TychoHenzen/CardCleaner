using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Worldgen.Pipeline;

namespace CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;

/// <summary>The terrain of a grid map: its map data in the shared cell size, waiting for a placement.</summary>
internal sealed class GridMapTerrain : IMapTerrain
{
    private readonly SimpleMapData _map;
    private readonly RegularGridMapData _data;

    public GridMapTerrain(SimpleMapData map)
    {
        _map = map;
        _data = new RegularGridMapData(map);
    }

    /// <inheritdoc />
    public IMapData MapData => _data;

    /// <inheritdoc />
    public IGeneratedMap Populate(MapPlacement placement)
    {
        _map.PlayerStart = _data.CellIdToPosition(placement.PlayerStartCell);
        _map.EnemyPositions = placement.EnemyCells.Select(_data.CellIdToPosition).ToList();
        return new SimpleGeneratedMap(_map);
    }
}
