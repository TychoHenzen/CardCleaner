using CardCleaner.Scripts.Core.Enumeration;
using Godot;
using BaseCardType = CardCleaner.Scripts.Features.Card.Models.BaseCardType;
using CardSignature = CardCleaner.Scripts.Features.Card.Models.CardSignature;
using CardSignatureResource = CardCleaner.Scripts.Features.Card.Models.CardSignatureResource;

namespace CardCleaner.Tests.Features.Card.Models;

[TestSuite]
[RequireGodotRuntime]
public class BaseCardTypeTest
{
    private static BaseCardType CreateTestCardType()
    {
        var cardType = new BaseCardType();
        cardType.TypeName = "Test Card";
        cardType.BaseSignature = new CardSignatureResource { Solidum = 0.5f };
        cardType.MatchRadius = 0.5f;
        cardType.BaseRarity = CardRarity.Common;
        cardType.BaseValue = 10.0f;
        cardType.BasePower = 1.0f;
        cardType.BaseCost = 1;
        return cardType;
    }

    [TestCase]
    public void TestCanMatchWithinRadius()
    {
        var cardType = CreateTestCardType();
        var closeSignature = new CardSignature(new[] { 0.7f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f });

        Assertions.AssertBool(cardType.CanMatch(closeSignature)).IsTrue();
    }

    [TestCase]
    public void TestMatchWeightCalculation()
    {
        var cardType = CreateTestCardType();
        var exactMatch = cardType.BaseSignature.ToSignature();
        var closeMatch = new CardSignature(new[] { 0.6f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f });
        var farMatch = new CardSignature(new[] { 1.0f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f });

        var exactWeight = cardType.CalculateMatchWeight(exactMatch);
        var closeWeight = cardType.CalculateMatchWeight(closeMatch);
        var farWeight = cardType.CalculateMatchWeight(farMatch);

        Assertions.AssertFloat(exactWeight).IsEqual(1.0f);
        Assertions.AssertThat(closeWeight).IsLess(exactWeight);
        Assertions.AssertThat(farWeight).IsEqual(0.0f); // Outside match radius
    }

    [TestCase]
    public static void WeaponAssetPreservesSignatureValues()
    {
        var cardType = ResourceLoader.Load<BaseCardType>("res://Assets/CardBases/Weapon.tres");

        Assertions.AssertThat(cardType).IsNotNull();
        Assertions.AssertThat(cardType.BaseSignature.ToSignature().Elements).IsEqual(new float[8]);
    }
}
