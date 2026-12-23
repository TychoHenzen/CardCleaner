namespace CardCleaner.Scripts.Features.Hand.Models;

/// <summary>A click on a store: the move it makes and the prompt that names it (null when it moves nothing).</summary>
public readonly record struct StoreClick(TransferDecision Decision, string? Prompt);
