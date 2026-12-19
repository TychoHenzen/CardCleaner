namespace CardCleaner.Scripts.Features.Shop.People;

/// <summary>What one frame of <see cref="FigureActor.Follow" /> decided: the yaw to turn to, if any, and the speed.</summary>
public readonly record struct FigureFrame(float? Yaw, float Speed);
