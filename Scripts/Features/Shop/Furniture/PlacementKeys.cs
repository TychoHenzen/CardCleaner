using System;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Furniture;

/// <summary>The keys that drive a placement session, bound to <see cref="PlacementActions" />.</summary>
internal sealed class PlacementKeys
{
    private readonly Node _owner;
    private readonly PlacementActions _actions;
    private IInputService? _input;

    public PlacementKeys(Node owner, PlacementActions actions) => (_owner, _actions) = (owner, actions);

    public void Bind(IInputService input)
    {
        _input = input;
        foreach (var binding in PlacementKeyTable.All)
            input.RegisterAction(_owner, binding.Action, binding.Key, ActionOf(binding.Command));
    }

    private Action ActionOf(PlacementCommand command) => command switch
    {
        PlacementCommand.Rotate => _actions.Rotate,
        PlacementCommand.Confirm => _actions.Confirm,
        PlacementCommand.Cancel => _actions.Cancel,
        PlacementCommand.PickUp => _actions.PickUp,
        _ => _actions.Pack,
    };

    public void Unbind() => _input?.UnregisterAllActions(_owner);
}
