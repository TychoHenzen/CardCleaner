using System;

namespace CardCleaner.Scripts.Features.Packs.Models;

internal sealed class RevealTimeline(int cards) : IRevealTimeline
{
    private const float SmallestScale = 0.01f;

    private readonly BoosterRevealPlan _plan = new(cards);
    private float _time;
    private float _intoHandAt = -1f;
    private int _released;

    public bool IsOver { get; private set; }

    public float PresentEase => OpeningTime.Ease(BoosterRevealPlan.PresentProgress(_time));

    public float TearProgress => BoosterRevealPlan.TearProgress(_time);

    public float VanishScale => MathF.Max(SmallestScale, 1f - OpeningTime.Ease(_plan.VanishProgress(_time)));

    public float RiseEase(int index) => OpeningTime.Ease(BoosterRevealPlan.RiseProgress(index, _time));

    public RevealStep Advance(float delta)
    {
        if (IsOver)
            return default;

        _time += delta;
        var first = _released;
        if (_released < cards && _time >= BoosterRevealPlan.ReleaseAt(_released))
            _released++;

        var sliding = _intoHandAt >= 0f;
        var slideEase = 0f;
        var give = false;
        if (sliding)
        {
            var progress = BoosterRevealPlan.IntoHandProgress(_time - _intoHandAt);
            slideEase = OpeningTime.Ease(progress);
            give = progress >= 1f;
        }

        var startSlide = _released == cards && !sliding && _time >= _plan.IntoHandStart;
        if (startSlide)
            _intoHandAt = _time;

        IsOver = give;
        return new RevealStep(first, _released - first, sliding, slideEase, give, startSlide);
    }

    public RevealStep Finish()
    {
        if (IsOver)
            return default;

        var first = _released;
        _released = cards;
        _time = _plan.Duration;
        IsOver = true;
        return new RevealStep(first, cards - first, false, 0f, true, false);
    }

    public bool Abandon()
    {
        if (IsOver)
            return false;

        IsOver = true;
        return true;
    }
}
