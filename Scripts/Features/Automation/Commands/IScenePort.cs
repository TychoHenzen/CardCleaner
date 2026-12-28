using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>The engine calls the inspection commands make.</summary>
public interface IScenePort
{
    /// <summary>The node at a path, or null. See <see cref="NodeResolution.Resolve{T}" />.</summary>
    ISceneNode? Resolve(string path);

    IEnumerable<ISceneNode> InGroup(string group);

    /// <summary>Every node under the root whose name matches the glob.</summary>
    IEnumerable<ISceneNode> Named(string pattern);
}
