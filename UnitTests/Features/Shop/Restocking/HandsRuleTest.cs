using CardCleaner.Scripts.Features.Shop.Restocking;

namespace CardCleaner.Tests.Features.Shop.Restocking;

/// <summary>When the restocker's hands take a container.</summary>
[TestSuite]
public class HandsRuleTest
{
    [TestCase]
    public void A_container_already_in_the_hands_is_held()
    {
        AssertThat(HandsRule.Take(true, true, true, false, false)).IsEqual(TakeVerdict.AlreadyHeld);
    }

    [TestCase]
    public void An_intact_container_is_taken_by_empty_hands()
    {
        AssertThat(HandsRule.Take(false, false, true, false, false)).IsEqual(TakeVerdict.Take);
    }

    [TestCase]
    public void Full_hands_refuse_another_container()
    {
        AssertThat(HandsRule.Take(false, true, true, false, false)).IsEqual(TakeVerdict.Refuse);
    }

    [TestCase]
    public void A_gone_opened_or_held_container_is_refused()
    {
        AssertThat(HandsRule.Take(false, false, false, false, false)).IsEqual(TakeVerdict.Refuse);
        AssertThat(HandsRule.Take(false, false, true, true, false)).IsEqual(TakeVerdict.Refuse);
        AssertThat(HandsRule.Take(false, false, true, false, true)).IsEqual(TakeVerdict.Refuse);
    }
}
