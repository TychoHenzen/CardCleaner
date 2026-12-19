namespace CardCleaner.Scripts.Features.Player.Services;

/// <summary>Builds the reset policy. A separate class so the service node never names the policy class.</summary>
public static class PlayerResetPolicies
{
    public static IPlayerResetPolicy Create() => new PlayerResetPolicy();
}
