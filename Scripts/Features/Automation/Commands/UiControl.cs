using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>
///     A node the UI commands read. <see cref="Text" /> is null for a control that shows none, and
///     <see cref="Viewport" /> is null for one drawn in the root window.
/// </summary>
public sealed record UiControl(string Path, string Type, string? Text, Rect2 Rect, bool IsButton, bool Disabled,
    string? Viewport);
