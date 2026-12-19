namespace CardCleaner.Scripts.Core.Services;

/// <summary>Builds the plain input router. A separate class so a node never names the router class.</summary>
public static class InputRouters
{
    public static IInputRouter Create() => new InputRouter();
}
