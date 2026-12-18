using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Models;

/// <summary>What the path overlay changes: the cells to erase first, then the cells to paint.</summary>
internal readonly record struct PathRepaint(IReadOnlyList<Vector2I> Erase, IReadOnlyList<PathCell> Paint);
