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
