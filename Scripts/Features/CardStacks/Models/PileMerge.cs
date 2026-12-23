namespace CardCleaner.Scripts.Features.CardStacks.Models;

/// <summary>A pile pouring into another (both indices into the piles): <paramref name="From" /> is emptied.</summary>
public readonly record struct PileMerge(int Into, int From);
