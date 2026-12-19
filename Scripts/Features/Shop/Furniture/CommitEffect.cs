namespace CardCleaner.Scripts.Features.Shop.Furniture;

/// <summary>What the controller does after a commit.</summary>
internal readonly record struct CommitEffect(bool EndsSession, bool RebakesNavigation, bool Succeeded);
