namespace CardCleaner.Scripts.Features.Hand.Models;

/// <summary>What the right button does to the container in front.</summary>
public enum ContainerUse
{
    /// <summary>A cardboard box's flaps swing open or shut.</summary>
    SwingLid,

    /// <summary>A booster box leaves the hand, used up, and its booster packs take its place.</summary>
    EmptyIntoHand,

    /// <summary>A booster opens in the hand, and its cards go into the hand.</summary>
    OpenInHand
}
