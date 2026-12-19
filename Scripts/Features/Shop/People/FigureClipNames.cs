using System;

namespace CardCleaner.Scripts.Features.Shop.People;

/// <summary>The names of the clips in a model that play each <see cref="FigureClip" />.</summary>
public readonly record struct FigureClipNames(string Idle, string Walk, string PickUp, string HandOver, string Refuse)
{
    /// <summary>The clip name that plays <paramref name="clip" />.</summary>
    public string For(FigureClip clip) => clip switch
    {
        FigureClip.Idle => Idle,
        FigureClip.Walk => Walk,
        FigureClip.PickUp => PickUp,
        FigureClip.HandOver => HandOver,
        FigureClip.Refuse => Refuse,
        _ => throw new ArgumentOutOfRangeException(nameof(clip), clip, null),
    };
}
