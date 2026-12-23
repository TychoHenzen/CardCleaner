using System.Collections.Generic;
using System.Linq;

namespace CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;

/// <summary>
///     Which things of the scene a save writes and a load frees, decided from plain facts the nodes report, and in
///     what order a load puts them back.
/// </summary>
internal static class SaveSelection
{
    /// <summary>A held card is saved with the hand, so the card list leaves out a card under the camera.</summary>
    internal static bool SavesWithCards(bool underCamera) => !underCamera;

    /// <summary>
    ///     A container the scene file placed and nobody has opened. An opened one has spilled its contents, and one
    ///     built in code has no scene to rebuild it from.
    /// </summary>
    internal static bool IsSealedContainer(bool isOpened, string? sceneFilePath) =>
        !isOpened && !string.IsNullOrEmpty(sceneFilePath);

    /// <summary>A container the scene file placed, which a load frees before it adds the saved ones.</summary>
    internal static bool IsSceneContainer(string? sceneFilePath) => !string.IsNullOrEmpty(sceneFilePath);

    /// <summary>The hand saves a container it holds with the hand, so the container list leaves it out.</summary>
    internal static bool SavesWithContainers(bool isHeld) => !isHeld;

    /// <summary>
    ///     A deck or pile lying in the scene: in the tree, not about to be freed, not empty, and not carried (a pile
    ///     the hand carries is saved and restored with the hand).
    /// </summary>
    internal static bool IsLooseBundle(bool isInTree, bool isQueuedForDeletion, int count, bool isHeld) =>
        isInTree && !isQueuedForDeletion && count > 0 && !isHeld;

    /// <summary>
    ///     Containers in the order a load locks them into their seats: a slot's lower seats fill first, so a stack
    ///     comes back in its saved order.
    /// </summary>
    internal static IEnumerable<T> InSeatOrder<T>(IEnumerable<(T Item, int Seat)> seated) =>
        seated.OrderBy(entry => entry.Seat).Select(entry => entry.Item);
}
