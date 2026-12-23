namespace CardCleaner.Scripts.Features.Card.Components;

/// <summary>What a slot does with a body that enters its trigger.</summary>
public enum SlotEntry
{
    /// <summary>The body is not this slot's to take: it is left alone.</summary>
    Ignore,

    /// <summary>The slot takes this stock but has no room: the body is pushed up and off.</summary>
    Eject,

    /// <summary>The body is locked into the slot.</summary>
    Lock
}
