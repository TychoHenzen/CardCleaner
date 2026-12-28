using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Composition;

/// <summary>The parts of the app scope that are engine objects, which the composition root node makes.</summary>
public interface IAppScopeEngine
{
    /// <summary>Frees the node services the last composition made.</summary>
    void FreeOwnedNodes();

    /// <summary>Registers the <see cref="ILog" /> that writes to the Godot output.</summary>
    void RegisterLogging(IServiceContainer container);

    /// <summary>Registers the other engine services and returns the asset paths among them.</summary>
    IAssetPaths RegisterEngineServices(IServiceContainer container);
}
