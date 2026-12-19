using System;

namespace CardCleaner.Scripts.Features.Shop.Furniture;

/// <summary>The node names of placed furniture.</summary>
public static class FurnitureNames
{
    /// <summary>The start of every placed piece's name.</summary>
    public const string Prefix = "Furniture";

    /// <summary>
    ///     The name a piece stands under: the saved name when it is a valid node name that no sibling has, otherwise
    ///     the first free <c>Furniture0</c>, <c>Furniture1</c> and so on.
    /// </summary>
    public static string Choose(string? saved, bool savedIsValid, Func<string, bool> taken)
    {
        ArgumentNullException.ThrowIfNull(taken);
        return saved is { Length: > 0 } && savedIsValid && !taken(saved) ? saved : Free(taken);
    }

    /// <summary>The first <c>Furniture&lt;n&gt;</c> that <paramref name="taken" /> does not report.</summary>
    public static string Free(Func<string, bool> taken)
    {
        ArgumentNullException.ThrowIfNull(taken);
        var index = 0;
        while (taken($"{Prefix}{index}"))
            index++;
        return $"{Prefix}{index}";
    }
}
