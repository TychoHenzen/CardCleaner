namespace CardCleaner.Scripts.Features.Hand.Models;

/// <summary>What one event of the right button does to the hand.</summary>
public enum RightButton
{
    /// <summary>The button was let go: an aimed drop is completed.</summary>
    CompleteDrop,

    /// <summary>A booster opens in the hand, so the press does nothing.</summary>
    Nothing,

    /// <summary>Shift picks up the aimed pile whole.</summary>
    TakePile,

    /// <summary>The container in front is used.</summary>
    UseFront,

    /// <summary>A card starts aiming a drop.</summary>
    AimDrop
}
