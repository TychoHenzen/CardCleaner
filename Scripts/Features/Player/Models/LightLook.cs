using Godot;

namespace CardCleaner.Scripts.Features.Player.Models;

/// <summary>What the player's spotlight shows. An unlit one has no colour or energy to apply.</summary>
public readonly record struct LightLook(bool Lit, Color Color, float Energy);
