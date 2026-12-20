using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Card.Services;
using CardCleaner.Scripts.Features.Packs.Models;
using CardCleaner.Scripts.Features.Shop.Pricing;

namespace CardCleaner.Tests.Features.Shop.Pricing;

[TestSuite]
public class PriceTagSheetTest
{
    [TestCase]
    public void NothingForSaleAsksZero()
    {
        AssertThat(PriceTagSheet.Asking(0, 9)).IsEqual(0);
        AssertThat(PriceTagSheet.CanPrice(0)).IsFalse();
        AssertThat(PriceTagSheet.Tag(0, 0)).IsEqual(string.Empty);
    }

    [TestCase]
    public void StockAsksItsSetPriceElseItsMarketPrice()
    {
        AssertThat(PriceTagSheet.Asking(4, null)).IsEqual(4);
        AssertThat(PriceTagSheet.Asking(4, 11)).IsEqual(11);
        AssertThat(PriceTagSheet.CanPrice(4)).IsTrue();
    }

    [TestCase]
    public void TheTagPrintsTheAskingPriceAndThePromptNamesIt()
    {
        AssertThat(PriceTagSheet.Tag(4, 11)).IsEqual("11");
        AssertThat(PriceTagSheet.Prompt(11)).IsEqual("Set price (now 11)");
    }

    [TestCase]
    public void AZeroSignatureCardIsAPlainCardAndAMagicalOneIsSpecial()
    {
        AssertThat(PriceTagSheet.CardName(CardRarity.Common, new CardSignature())).IsEqual("Common card");
        AssertThat(PriceTagSheet.CardName(CardRarity.Rare, new CardSignature().With(Element.Lumines, 0.4f)))
            .IsEqual("Rare special card");
    }

    [TestCase]
    public void AZeroSignatureCardIsWorthTheMinimum()
    {
        AssertThat(CardMarketValue.For(CardRarity.Common, new CardSignature())).IsEqual(CardValue.MinimumCardPrice);
    }

    [TestCase]
    public void ASpecialCardIsWorthAtLeastTheMultiplier()
    {
        var signature = new CardSignature().With(Element.Lumines, 0.4f);
        var value = CardMarketValue.For(SignatureCardHelper.DetermineRarity([signature]), signature);

        AssertBool(value >= CardValue.SpecialMultiplier * CardValue.MinimumCardPrice).IsTrue();
    }

    [TestCase]
    public void AStoredItemCarriesItsPriceAndCanBeGivenAnother()
    {
        StoredItem card = new StoredCard(null, null, 7);
        StoredItem pack = new StoredContainer("res://x.tscn", CardContainerKind.Pack, null, null);

        AssertThat(StoredItemPrices.Of(card)).IsEqual(7);
        AssertThat(StoredItemPrices.Of(pack)).IsNull();
        AssertThat(StoredItemPrices.Of(StoredItemPrices.With(card, 12))).IsEqual(12);
        AssertThat(StoredItemPrices.Of(StoredItemPrices.With(pack, 3))).IsEqual(3);
        AssertThat(StoredItemPrices.Of(StoredItemPrices.With(card, null))).IsNull();
    }

    [TestCase]
    public void AMarketPriceOrZeroForABox()
    {
        AssertThat(ProductMarketPrices.ForOrZero(CardContainerKind.Booster)).IsEqual(ProductMarketPrices.BoosterPrice);
        AssertThat(ProductMarketPrices.ForOrZero(CardContainerKind.Pack)).IsEqual(ProductMarketPrices.PackPrice);
        AssertThat(ProductMarketPrices.ForOrZero(CardContainerKind.Box)).IsEqual(0);
    }
}
