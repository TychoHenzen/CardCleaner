using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>The engine calls the UI commands make.</summary>
public interface IUiPort
{
    /// <summary>Every control of the tree that is visible.</summary>
    IReadOnlyList<UiControl> VisibleControls();

    /// <summary>The node at a path, or null; not a button unless it is one.</summary>
    UiControl? At(string path);

    /// <summary>Sends the button at <paramref name="path" /> its pressed signal.</summary>
    void SignalPressed(string path);
}
