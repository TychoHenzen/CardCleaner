using System.Collections.Generic;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Services.Session;

namespace CardCleaner.Tests.Features.Deckbuilder.Services.Session;

/// <summary>
/// The map seed that the session computes from its map cards: the same cards, in the same order, give the same seed.
/// </summary>
[TestSuite]
public class MapSeedingTest
{
    private static readonly CardSignature CardA = new(new[] { 0.5f, -0.3f, 0.8f, 0f, 0f, 0f, 0f, 0f });
    private static readonly CardSignature CardB = new(new[] { 1f, 0f, -0.5f, 0.25f, 0f, 0f, 0f, 0f });

    [TestCase]
    public void TheSameCardsReturnTheSameSeed()
    {
        var first = new List<CardSignature> { CardA, CardB };
        var second = new List<CardSignature>
        {
            new(new[] { 0.5f, -0.3f, 0.8f, 0f, 0f, 0f, 0f, 0f }),
            new(new[] { 1f, 0f, -0.5f, 0.25f, 0f, 0f, 0f, 0f })
        };

        AssertThat(MapSeeding.ComputeSeedFromCards(first)).IsEqual(MapSeeding.ComputeSeedFromCards(second));
    }

    [TestCase]
    public void DifferentCardsReturnDifferentSeeds()
    {
        var first = new List<CardSignature> { CardA };
        var second = new List<CardSignature> { new(new[] { 0.6f, -0.3f, 0.8f, 0f, 0f, 0f, 0f, 0f }) };

        AssertThat(MapSeeding.ComputeSeedFromCards(first)).IsNotEqual(MapSeeding.ComputeSeedFromCards(second));
    }

    [TestCase]
    public void TheOrderOfTheCardsMatters()
    {
        var ab = new List<CardSignature> { CardA, CardB };
        var ba = new List<CardSignature> { CardB, CardA };

        AssertThat(MapSeeding.ComputeSeedFromCards(ab)).IsNotEqual(MapSeeding.ComputeSeedFromCards(ba));
    }
}
