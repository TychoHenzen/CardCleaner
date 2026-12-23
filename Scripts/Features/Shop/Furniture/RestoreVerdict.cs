namespace CardCleaner.Scripts.Features.Shop.Furniture;

/// <summary>What a record of a placed piece comes to when it is restored.</summary>
public enum RestoreVerdict
{
    /// <summary>The catalog has no item of that id; the record is skipped.</summary>
    UnknownItem,

    /// <summary>The pose is not valid on the floor; the piece comes back packed in its box.</summary>
    NoFit,

    /// <summary>The piece stands at the saved pose.</summary>
    Fits
}
