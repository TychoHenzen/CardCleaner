using System;

namespace CardCleaner.Scripts.Features.Packs.Models;

/// <summary>Builds the stock of a cardboard box. The box's node holds it as <see cref="ICartonStock" />.</summary>
public static class CartonStocks
{
    /// <summary>
    ///     A stock for a box that came packed with its child scene. <paramref name="childScene" /> and
    ///     <paramref name="seedForSave" /> are asked when they are needed, since the box can change under the node.
    /// </summary>
    public static ICartonStock Create(Func<string?> childScene, Func<ulong?> seedForSave) =>
        new CartonStock(childScene, seedForSave);
}
