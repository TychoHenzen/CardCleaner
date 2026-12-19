namespace CardCleaner.Scripts.Features.Shop.Furniture;

/// <summary>Why a request to carry or pack a piece was turned down.</summary>
internal enum PlacementRefusal
{
    /// <summary>The request goes ahead.</summary>
    None,

    /// <summary>A piece is already carried, or there is nothing to carry. Nothing is said.</summary>
    Busy,

    /// <summary>The piece is a shelf that holds stock.</summary>
    Stocked,

    /// <summary>The scene lacks something the request needs. An error is logged.</summary>
    Unusable
}
