namespace CardCleaner.Scripts.Features.Portal.Models;

/// <summary>Builds the <see cref="ISeamDoorway" /> of a wall seam.</summary>
public static class SeamDoorways
{
    public static ISeamDoorway Create() => new SeamDoorway();
}
