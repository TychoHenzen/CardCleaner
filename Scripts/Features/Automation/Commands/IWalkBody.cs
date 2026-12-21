using CardCleaner.Scripts.Features.Player.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>The player a walk moves: its controller's position and reset count, paths and the forward action.</summary>
public interface IWalkBody : IResetCounted
{
    Vector3 Position { get; }

    /// <summary>Holds or releases the forward action.</summary>
    void Forward(string action, bool pressed, float strength);
}
