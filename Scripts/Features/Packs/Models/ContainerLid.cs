using System;
using CardCleaner.Scripts.Core.Numerics;

namespace CardCleaner.Scripts.Features.Packs.Models;

internal sealed class ContainerLid(float seconds) : IContainerLid
{
    public bool IsOpen { get; private set; }

    public float Progress { get; private set; }

    public bool Moving => !CoreMath.IsEqualApprox(Progress, Target);

    private float Target => IsOpen ? 1f : 0f;

    public void SetOpen(bool open, bool instantly)
    {
        IsOpen = open;
        if (instantly)
            Progress = Target;
    }

    public void Advance(float delta)
    {
        var step = delta / seconds;
        var gap = Target - Progress;
        Progress = MathF.Abs(gap) <= step ? Target : Progress + MathF.Sign(gap) * step;
    }
}
