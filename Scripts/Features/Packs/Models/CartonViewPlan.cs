using System;
using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Packs.Models;

/// <summary>
///     One thing a cardboard box shows: a still copy of a booster pack or booster box (<paramref name="ScenePath" />
///     names its scene), or, when the path is null, a block of cards of the given <paramref name="Size" />. The
///     <paramref name="Pose" /> is in the box's frame.
/// </summary>
public readonly record struct CartonViewEntry(string? ScenePath, Transform3D Pose, Vector3 Size);

/// <summary>
///     What a cardboard box shows for what it holds, where the packer put each item: each booster pack and booster box
///     as a copy turned to its pose, and each run of cards as one block as tall as the cards in it. A run of cards is
///     one block for as long as each card lies straight on the one before it.
/// </summary>
public static class CartonViewPlan
{
    private const float Epsilon = 1e-4f;

    /// <summary>The rotation that turns an item from lying flat into <paramref name="pose" />.</summary>
    public static Basis BasisOf(ItemPose pose)
    {
        var quarter = MathF.PI / 2f;
        return pose switch
        {
            ItemPose.Turned => new Basis(Vector3.Up, quarter),
            ItemPose.OnEnd => new Basis(Vector3.Right, -quarter),
            ItemPose.OnEndTurned => new Basis(Vector3.Up, quarter) * new Basis(Vector3.Right, -quarter),
            _ => Basis.Identity
        };
    }

    /// <summary>What to show for <paramref name="contents" />, in the order the items lie.</summary>
    public static IReadOnlyList<CartonViewEntry> Of(BoxContents contents)
    {
        var entries = new List<CartonViewEntry>();
        var index = 0;
        while (index < contents.Count)
        {
            if (contents.Items[index] is StoredContainer container)
            {
                entries.Add(ContainerEntry(container.ScenePath, contents.Placed[index]));
                index++;
                continue;
            }

            var end = CardRunEnd(contents, index);
            entries.Add(CardStackEntry(contents.Placed[index],
                contents.Placed[end - 1].Max.Y - contents.Placed[index].Min.Y));
            index = end;
        }

        return entries;
    }

    // The end of the run of cards starting at start: each card lies straight on the one before it.
    private static int CardRunEnd(BoxContents contents, int start)
    {
        var end = start + 1;
        while (end < contents.Count && contents.Items[end] is StoredCard && OnTop(contents.Placed[end - 1],
                   contents.Placed[end]))
            end++;

        return end;
    }

    private static bool OnTop(PackedItem below, PackedItem above) =>
        above.Pose == below.Pose && MathF.Abs(above.Min.X - below.Min.X) < Epsilon
                                 && MathF.Abs(above.Min.Z - below.Min.Z) < Epsilon
                                 && MathF.Abs(above.Min.Y - below.Max.Y) < Epsilon;

    // The copy's origin is the middle of its base, so it is lowered by half its height from the item's centre.
    private static CartonViewEntry ContainerEntry(string scenePath, PackedItem item)
    {
        var basis = BasisOf(item.Pose);
        var halfHeight = new Vector3(0f, ItemShapes.Size(item.Shape).Y / 2f, 0f);
        return new CartonViewEntry(scenePath,
            new Transform3D(basis, CartonSpace.CenterOf(item) - basis * halfHeight), Vector3.Zero);
    }

    private static CartonViewEntry CardStackEntry(PackedItem bottom, float height)
    {
        var centre = CartonSpace.CenterOf(bottom);
        centre.Y = CartonSpace.Floor + bottom.Min.Y + height / 2f;
        var card = ItemShapes.Size(ItemShape.Card);
        return new CartonViewEntry(null, new Transform3D(BasisOf(bottom.Pose), centre),
            new Vector3(card.X, height, card.Z));
    }
}
