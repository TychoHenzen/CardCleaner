using System.Collections.Generic;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.Packs.Models;
using Godot;
using CardCleaner.Scripts.Features.Shop.Checkout;

namespace CardCleaner.Scripts.Features.Packs.Components;

/// <summary>
///     Shows what a cardboard box holds where the packer put each item: a still copy of each booster pack and booster
///     box (<see cref="StockItemLook" />), turned to its pose, and each stack of cards as one block with a card back on
///     top, as tall as the cards in it. A box of cards alone shows the packer's four stacks (<see
///     cref="BoxPacker.CardStacks" />); a run of cards is one block for as long as each card lies straight on the one
///     before it. Built from scratch on every change; nothing in it collides. No node of it lives outside the tree: the
///     old copies are freed at once and each scene's template only lasts one build.
/// </summary>
public partial class CartonView : Node3D
{
    private StandardMaterial3D? _edgeMaterial;
    private StandardMaterial3D? _backMaterial;

    /// <summary>Replaces what the view shows with <paramref name="contents" />.</summary>
    public void Show(BoxContents contents)
    {
        // The copies are plain meshes and labels that nothing else holds, so they go at once, not at the end of the
        // frame: a box that changes several times in one frame never keeps old copies around outside the tree.
        foreach (var child in GetChildren())
            child.Free();

        // One still copy per scene, copied again for each item of that scene and freed when this build is done.
        var looks = new Dictionary<string, StockItemLook?>();
        try
        {
            foreach (var entry in CartonViewPlan.Of(contents))
                Add(entry, looks);
        }
        finally
        {
            foreach (var look in looks.Values)
                look?.Discard();
        }
    }

    private void Add(CartonViewEntry entry, Dictionary<string, StockItemLook?> looks)
    {
        if (entry.ScenePath == null)
        {
            CardBlockLook.AddBlock(this, entry.Size, entry.Pose,
                _edgeMaterial ??= CardBlockLook.EdgeMaterial(), _backMaterial ??= CardBlockLook.BackMaterial());
        }
        else if (LookOf(entry.ScenePath, looks)?.Node.Duplicate() is Node3D copy)
        {
            copy.Transform = entry.Pose;
            AddChild(copy);
        }
    }

    private static StockItemLook? LookOf(string scenePath, Dictionary<string, StockItemLook?> looks)
    {
        if (looks.TryGetValue(scenePath, out var look))
            return look;

        var body = ResourceLoader.Load<PackedScene>(scenePath)?.Instantiate<Node3D>();
        look = body == null ? null : StockItemLook.Capture(body);
        body?.Free();
        looks[scenePath] = look;
        return look;
    }
}
