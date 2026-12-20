using CardCleaner.Scripts.Features.Shop.People;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Customers;

/// <summary>What a figure shows at a level: the clip it plays (null for none) and the level it faces.</summary>
internal readonly record struct PickShown(FigureClip? Clip, Vector3? Face);
