using System.Linq;
using CardCleaner.Scripts.Features.Packs.Components;
using CardCleaner.Scripts.Features.Packs.Models;
using Godot;
using CardCleaner.Scripts.Features.Shop.Ordering;
using CardCleaner.Scripts.Features.Shop.Progression;
using CardCleaner.Tests.Features.Shop.Furniture;

namespace CardCleaner.Tests.Features.Shop.Ordering;

/// <summary>
/// The backoffice catalog is the Stock app's data: it sells stock only (a box, a pack, a booster), each a container the
/// player carries to a shelf. Furniture is sold boxed by the Furniture app (<see cref="FurnitureOrderCatalogTest"/>).
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class BackofficeCatalogTest
{
    private const string CatalogPath = "res://Data/Shop/BackofficeCatalog.tres";

    private static readonly string[] ExpectedIds =
        ["cardboard_box", "pack", "booster"];

    private OrderCatalog _catalog = null!;

    [BeforeTest]
    public void Setup()
    {
        _catalog = GD.Load<OrderCatalog>(CatalogPath);
    }

    [TestCase]
    public void CatalogListsTheBoxThePackAndTheBooster()
    {
        AssertThat(_catalog).IsNotNull();
        AssertThat(_catalog.Items.Select(i => i.Id).ToArray()).IsEqual(ExpectedIds);
    }

    [TestCase]
    public void EveryItemHasANamePriceAndScene()
    {
        foreach (var item in _catalog.Items)
        {
            AssertBool(string.IsNullOrWhiteSpace(item.DisplayName)).IsFalse();
            AssertBool(item.Price > 0).IsTrue();
            AssertThat(item.Scene).IsNotNull();
        }
    }

    [TestCase]
    public void ItemsHaveNoThumbnailYet()
    {
        foreach (var item in _catalog.Items)
        {
            AssertThat(item.Thumbnail).IsNull();
        }
    }

    [TestCase]
    public void EveryItemSceneIsAContainerThePlayerCanCarry()
    {
        foreach (var item in _catalog.Items)
        {
            var instance = item.Scene!.Instantiate<Node3D>();
            AddNode(instance);

            AssertThat(instance).IsInstanceOf<RigidBody3D>();
            AssertThat(instance).IsInstanceOf<CardContainer>();
        }
    }

    [TestCase]
    public void TheCatalogSellsEveryKindOfSealedProductUnderItsId()
    {
        var ids = _catalog.Items.Select(item => item.Id).ToList();

        foreach (var kind in new[] { CardContainerKind.Box, CardContainerKind.Pack, CardContainerKind.Booster })
            AssertThat(ids.Contains(ProductIds.IdOf(kind))).IsTrue();
    }

    [TestCase]
    public void TheWholesaleCostOfAProductIsThePriceOfItsRowInTheCatalog()
    {
        var costs = AutoFree(new WholesaleCosts { Wholesale = _catalog })!;

        AssertBool(costs.WholesaleFor(CardContainerKind.Booster) == 2).IsTrue();
        AssertBool(costs.WholesaleFor(CardContainerKind.Pack) == 10).IsTrue();
    }

    [TestCase]
    public void WithoutACatalogNothingHasAWholesaleCost()
    {
        var costs = AutoFree(new WholesaleCosts())!;

        AssertBool(costs.WholesaleFor(CardContainerKind.Booster).HasValue).IsFalse();
    }

    [TestCase]
    public void EveryItemHasAnUnlockRow()
    {
        foreach (var item in _catalog.Items)
            AssertThat(UnlockCatalog.Default.RequiredLevel(item.Id)).IsNotNull();
    }
}
