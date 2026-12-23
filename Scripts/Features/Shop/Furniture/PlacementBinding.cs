using Godot;

namespace CardCleaner.Scripts.Features.Shop.Furniture;

/// <summary>One placement key: the action's name in the input service, its default key and what it asks for.</summary>
internal readonly record struct PlacementBinding(string Action, Key Key, PlacementCommand Command);
