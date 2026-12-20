namespace CardCleaner.Scripts.Features.Packs.Models;

/// <summary>Builds the flaps of a cardboard box. The box's node holds them as <see cref="IContainerLid" />.</summary>
public static class ContainerLids
{
    /// <summary>Flaps that swing from shut to open in <paramref name="seconds" />.</summary>
    public static IContainerLid Create(float seconds) => new ContainerLid(seconds);
}
