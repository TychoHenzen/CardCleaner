using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;

/// <summary>The atlas coordinates a transition map names, or the message that says why it names none.</summary>
internal sealed record TransitionMapRead(IReadOnlyList<Vector2I>? Coordinates, string? Message);
