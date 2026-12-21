using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.CardStacks.Models;

/// <summary>A new pile: the cards it is made of (indices into the loose cards) and where its base goes.</summary>
public sealed record NewPile(IReadOnlyList<int> Cards, Vector3 At);
