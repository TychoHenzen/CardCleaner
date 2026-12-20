namespace CardCleaner.Scripts.Features.Card.Services;

/// <summary>One element's gem: which sign it shows and how strong the element is, from 0 to 1.</summary>
public readonly record struct GemLook(bool Positive, float Intensity);
