using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Core.DependencyInjection;

/// <summary>The container, callback queue and resolver that a composition registers into.</summary>
public interface IServiceHost : IServiceResolver
{
    IServiceContainer Container { get; }

    void ExecutePendingCallbacks();

    /// <summary>Drops the scene scope and the callbacks that waited for it.</summary>
    void LeaveScene();
}
