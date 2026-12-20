namespace CardCleaner.Scripts.Features.Card.Controllers;

/// <summary>
///     What a <see cref="CardController" /> decides without touching the tree: how it can be picked up, how it is
///     named in a save, which of the nodes under it are its parts, and the names it uses.
/// </summary>
public static class CardControllerRules
{
    /// <summary>The group every card joins.</summary>
    public const string Group = "Cards";

    /// <summary>The collision layer of a card in play.</summary>
    public const uint CollisionLayer = 2;

    /// <summary>The child that outlines a card the player aims at.</summary>
    public const string OutlineNode = "OutlineBox";

    /// <summary>The hint shown when the player aims at a card.</summary>
    public const string Prompt = "Pick up card";

    /// <summary>The saved keys of a card.</summary>
    public const string SignatureKey = "signature";

    public const string LookSeedKey = "lookSeed";
    public const string PositionKey = "position";
    public const string RotationKey = "rotation";

    /// <summary>
    ///     Arm's reach in metres, as for boxes and packs (CardContainer); a card across the room is not picked up.
    /// </summary>
    public const float InteractionRange = 4.5f;

    /// <summary>A card offers a click unless it is held (reparented to the camera).</summary>
    public static bool CanInteract(bool held) => !held;

    /// <summary>The id a card is saved under.</summary>
    public static string UniqueId(ulong instanceId) => $"card_{instanceId}";

    /// <summary>What a card does with a node under it: <paramref name="isFace" /> wins over the other two.</summary>
    public static CardPart PartOf(bool isFace, bool isComponent, bool isPhysics)
    {
        if (isFace) return CardPart.Face;
        if (!isComponent) return CardPart.Other;

        return isPhysics ? CardPart.PhysicsComponent : CardPart.Component;
    }
}
