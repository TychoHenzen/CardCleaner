using Godot;

namespace CardCleaner.Scripts.Features.CardStacks.Models;

/// <summary>A pile as the gathering rules see it: the middle of its base and how many cards it holds.</summary>
public readonly record struct PileSpot(Vector3 At, int Count);
