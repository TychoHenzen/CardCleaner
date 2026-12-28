using System.Collections.Generic;

namespace CardCleaner.Scripts.Composition;

/// <summary>What gets registered in which scope, and when the scene scope is dropped.</summary>
public interface ICompositionFlow
{
    /// <summary>
    ///     Whether this root composes: only the "Services" autoload does, and any other one logs why not.
    /// </summary>
    bool Accepts(bool underTreeRoot, string name);

    void ComposeAppScope();

    /// <summary>
    ///     Registers the services of the scene's providers, then runs the callbacks that waited for them. Providers
    ///     register the same nodes again when called twice, so a repeated pass changes nothing.
    /// </summary>
    void ComposeSceneScope(IEnumerable<object> providers);

    /// <summary>Remembers the scene whose providers the scene scope holds.</summary>
    void SceneArrived(object? scene);

    /// <summary>Drops the scene scope when the removed node is that scene.</summary>
    void NodeRemoved(object node);

    /// <summary>Injects the node if it asks for services.</summary>
    void Inject(object node);
}
