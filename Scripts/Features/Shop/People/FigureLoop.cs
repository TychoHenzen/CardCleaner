namespace CardCleaner.Scripts.Features.Shop.People;

/// <summary>The loop a figure plays and the playback speed that goes with it.</summary>
public readonly record struct FigureLoop(FigureClip Clip, float SpeedScale);
