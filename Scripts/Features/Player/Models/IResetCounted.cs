namespace CardCleaner.Scripts.Features.Player.Models;

/// <summary>Counts how often a body was put back after it got stuck or left the floor.</summary>
public interface IResetCounted
{
    /// <summary>How often the stuck and out-of-bounds handling has teleported the body.</summary>
    int ResetCount { get; }
}
