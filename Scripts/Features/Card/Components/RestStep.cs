namespace CardCleaner.Scripts.Features.Card.Components;

/// <summary>The seconds a card carries into its next physics step, and whether it freezes on this one.</summary>
public readonly record struct RestStep(float Rested, bool Freeze);
