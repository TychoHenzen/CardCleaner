namespace CardCleaner.Scripts.Features.Packs.Models;

/// <summary>
///     What a booster opening does in one frame, for the node to carry out. <paramref name="ReleaseCount" /> cards,
///     from the one at <paramref name="FirstRelease" />, leave the booster; the cards then either spread
///     (<paramref name="Sliding" /> false) or slide into the hand by <paramref name="SlideEase" />; when
///     <paramref name="Give" /> is set the cards join the hand, and when <paramref name="StartSlide" /> is set the
///     slide begins with the next frame.
/// </summary>
public readonly record struct RevealStep(
    int FirstRelease, int ReleaseCount, bool Sliding, float SlideEase, bool Give, bool StartSlide);

/// <summary>
///     The clock of a booster opening in the hand, timed by <see cref="BoosterRevealPlan" />: the booster comes to the
///     middle of the view, its strip tears off, its cards leave it one by one and spread into a fan, and the fan then
///     slides into the hand. It holds the time, how many cards left and which phase it is in, and says what each frame
///     asks of the node.
/// </summary>
public interface IRevealTimeline
{
    /// <summary>True once the cards are in the hand, or once the opening was abandoned.</summary>
    bool IsOver { get; }

    /// <summary>How eased the booster's move to the middle of the view is, from 0 to 1.</summary>
    float PresentEase { get; }

    /// <summary>How far the strip has torn off, from 0 to 1.</summary>
    float TearProgress { get; }

    /// <summary>The scale of the empty booster as it vanishes: 1 whole, down to a sliver.</summary>
    float VanishScale { get; }

    /// <summary>How eased the rise of the card at <paramref name="index" /> into the fan is, from 0 to 1.</summary>
    float RiseEase(int index);

    /// <summary>Moves the opening on by <paramref name="delta" /> seconds.</summary>
    RevealStep Advance(float delta);

    /// <summary>Ends the opening as if its time ran out: every card still inside comes out and all are given.</summary>
    RevealStep Finish();

    /// <summary>
    ///     Marks the opening over because its booster left the tree. True when it was not over yet, so the cards that
    ///     are out must be handed on.
    /// </summary>
    bool Abandon();
}
