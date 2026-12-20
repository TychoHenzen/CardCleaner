namespace CardCleaner.Scripts.Features.Packs.Models;

/// <summary>
///     What a card container (a cardboard box, a booster box, a booster pack) may do, decided over what it is and what
///     it has, so no node is needed to ask.
/// </summary>
public static class ContainerRules
{
    /// <summary>True for a cardboard box, whose flaps open in the hand; a booster box empties whole instead.</summary>
    public static bool HasLid(CardContainerKind kind) => kind == CardContainerKind.Box;

    /// <summary>
    ///     Whether the container has anything to open into. A booster needs a card spawner and a way to roll its cards
    ///     (a test generator, a content seed or a shared random source), so one with none stays closed, as it did
    ///     before seeds existed; a box or a booster box needs the scene of what it holds.
    /// </summary>
    public static bool HasContents(CardContainerKind kind, bool hasSpawning, bool hasGenerator, bool hasSeed,
        bool hasRandom, bool hasChildScene) =>
        kind == CardContainerKind.Booster
            ? hasSpawning && (hasGenerator || hasSeed || hasRandom)
            : hasChildScene;

    /// <summary>
    ///     Whether the hand router may plan a pick-up. A cardboard box can always be carried, even empty, so the player
    ///     can take it to the trash can.
    /// </summary>
    public static bool CanInteract(CardContainerKind kind, bool opened, bool held, bool hasContents) =>
        !opened && !held && (kind == CardContainerKind.Box || hasContents);

    /// <summary>Items inside: what a cardboard box holds, or the eight a booster box or booster holds.</summary>
    public static int Remaining(int? stored) => stored ?? CardContainerLayout.ItemsPerContainer;

    /// <summary>Whether the flaps may be set: a booster box, a booster or an opened container has none.</summary>
    public static bool CanSetLid(CardContainerKind kind, bool opened) => HasLid(kind) && !opened;

    /// <summary>Whether an open, unopened cardboard box may put one item into a store.</summary>
    public static bool CanTakeOne(bool lidOpen, bool opened) => lidOpen && !opened;

    /// <summary>Whether a held, unopened booster box with a booster scene may empty into the hand.</summary>
    public static bool CanEmptyIntoHand(CardContainerKind kind, bool opened, bool held, bool hasContents) =>
        kind == CardContainerKind.Pack && !opened && held && hasContents;

    /// <summary>Whether a held, unopened booster that has its contents may open in the hand.</summary>
    public static bool CanOpenInHand(CardContainerKind kind, bool opened, bool held, bool hasContents) =>
        kind == CardContainerKind.Booster && !opened && held && hasContents;
}
