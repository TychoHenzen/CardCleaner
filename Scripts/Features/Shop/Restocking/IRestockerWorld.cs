using System;
using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Restocking;

/// <summary>
///     What the restocker's plain brain asks of the engine: where the restocker stands, what the shop holds, what
///     its hands do and where it walks. The restocker node's world answers it with the tree, the hands and the
///     navigation agent.
/// </summary>
public interface IRestockerWorld
{
    /// <summary>Raised when a walk started with <see cref="WalkTo" /> reaches its point.</summary>
    event Action? Arrived;

    /// <summary>Raised when a walk cannot go on: no path, or the restocker is stuck.</summary>
    event Action? Blocked;

    /// <summary>Where the restocker stands.</summary>
    Vector3 Position { get; }

    /// <summary>Where the scene placed the restocker, which it returns to when idle.</summary>
    Vector3 Home { get; }

    /// <summary>True while the game tree is paused.</summary>
    bool Paused { get; }

    /// <summary>True while the hands hold a container.</summary>
    bool Carrying { get; }

    /// <summary>How many items a product shelf takes from the carried container, 0 with empty hands.</summary>
    int CarriedProducts { get; }

    /// <summary>
    ///     Scans the shop and keeps the result for the calls below. While the restocker carries a container, that
    ///     container is the only source.
    /// </summary>
    IRestockView Gather();

    /// <summary>The free levels of a fresh scan, which does not replace the one <see cref="Gather" /> kept.</summary>
    IReadOnlyList<FreeSlot> PeekSlots();

    /// <summary>Starts a walk to the point.</summary>
    void WalkTo(Vector3 point);

    /// <summary>Walks one physics step along the path of the current walk.</summary>
    void Walk(double delta);

    /// <summary>Takes the source of the kept scan into the hands. False when it is gone or cannot be taken.</summary>
    bool Take(int sourceId);

    /// <summary>Locks the carried container onto a level of the kept scan. False, still carried, when refused.</summary>
    bool Shelve(int slotId);

    /// <summary>True while the hands hold a container and the shelf of the kept scan is still there.</summary>
    bool CanUnpackAt(int shelfId);

    /// <summary>Unpacks the carried box at a shelf of the kept scan. False when the shelf refuses it.</summary>
    bool Unpack(int shelfId);

    /// <summary>
    ///     Picks the rack level that takes the carried container and returns where to stand to shelve it there, or
    ///     null when no rack level takes it.
    /// </summary>
    Vector3? BeginPutBack();

    /// <summary>Locks the carried container onto the level that <see cref="BeginPutBack" /> picked.</summary>
    bool FinishPutBack();

    /// <summary>Sets the carried container down at the restocker's feet, and forgets the picked rack level.</summary>
    void SetDown();
}
