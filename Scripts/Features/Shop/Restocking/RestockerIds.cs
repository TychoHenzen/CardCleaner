using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Shop.Restocking;

/// <summary>
///     Hands out the planner's integer ids so that a node keeps the same id across scans. The job's blocked list
///     holds ids, so an id that moved when another node left the tree would block the wrong pair. Ids count up in the
///     order nodes are first seen (scene-tree order on the first scan). A node is known by its instance id.
/// </summary>
internal sealed class RestockerIds
{
    private readonly Dictionary<ulong, int> _ids = new();

    public int For(ulong instanceId)
    {
        if (!_ids.TryGetValue(instanceId, out var id))
        {
            id = _ids.Count;
            _ids[instanceId] = id;
        }

        return id;
    }
}
