namespace CardCleaner.Scripts.Features.Shop.Restocking;

/// <summary>Builds the plain brain behind the restocker node.</summary>
public static class RestockerBrains
{
    public static IRestockerBrain Create() => new RestockerBrain();
}
