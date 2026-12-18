using System;
using System.Linq;

namespace CardCleaner.Scripts.Core.DependencyInjection;

/// <summary>
///     What the scene scan decides about a node's type: whether it is a service, which types it registers under and
///     which setting reverts to a default. The provider node walks the tree and registers what this says.
/// </summary>
public static class ServiceDiscovery
{
    public const bool DefaultEnableDebugLogging = true;

    /// <summary>The [Service] attribute of the type, or null when it is not a service.</summary>
    public static ServiceAttribute? AttributeOf(Type nodeType) =>
        nodeType.GetCustomAttributes(typeof(ServiceAttribute), false).Cast<ServiceAttribute>().FirstOrDefault();

    /// <summary>
    ///     The types a service node registers under: the attribute's, or when it names none, every interface the node
    ///     implements except the provider interface and the engine's own.
    /// </summary>
    public static Type[] ServiceTypesOf(Type nodeType, ServiceAttribute attribute) =>
        attribute.ServiceTypes.Length > 0
            ? attribute.ServiceTypes
            : nodeType.GetInterfaces()
                .Where(i => i != typeof(Interfaces.IServiceProvider) &&
                            !i.Name.StartsWith("Godot", StringComparison.Ordinal))
                .ToArray();

    /// <summary>Whether the node also registers under its own type, unless the types already name it.</summary>
    public static bool RegistersConcreteType(Type nodeType, Type[] serviceTypes) => !serviceTypes.Contains(nodeType);

    /// <summary>The default of the named setting, or null for a name that is not a setting.</summary>
    public static object? DefaultFor(string property) =>
        property == "EnableDebugLogging" ? DefaultEnableDebugLogging : null;
}
