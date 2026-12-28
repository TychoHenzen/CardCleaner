namespace CardCleaner.Scripts.Features.Automation;

/// <summary>What one walk moves and reads.</summary>
public sealed record WalkRig(IWalkBody Body, IViewAim Aim, IPointer Mouse, IFrameClock Clock, ISessionPort Session);
