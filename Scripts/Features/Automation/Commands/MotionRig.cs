namespace CardCleaner.Scripts.Features.Automation;

/// <summary>What the motion commands move and read.</summary>
public sealed record MotionRig(IMotionPort Motion, IViewAim Aim, IPointer Mouse, IFrameClock Clock,
    ISessionPort Session);
