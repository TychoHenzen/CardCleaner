using CardCleaner.Scripts.Core.Interfaces;
using Godot;
using IServiceProvider = CardCleaner.Scripts.Core.Interfaces.IServiceProvider;

namespace CardCleaner.Scripts.Core.DependencyInjection;

/// <summary>
/// Automatically discovers and registers services from child nodes with [Service] attribute.
/// Add this to any scene and it will recursively scan its children for services.
/// </summary>
public partial class AutoServiceProvider : Node, IServiceProvider
{
    [Export] public bool EnableDebugLogging { get; set; } = ServiceDiscovery.DefaultEnableDebugLogging;

    public override bool _PropertyCanRevert(StringName property) =>
        ServiceDiscovery.DefaultFor(property.ToString()) != null || base._PropertyCanRevert(property);

    public override Variant _PropertyGetRevert(StringName property) =>
        ServiceDiscovery.DefaultFor(property.ToString()) switch
        {
            bool value => value,
            _ => base._PropertyGetRevert(property)
        };

    public void RegisterServices(IServiceContainer container)
    {
        var discoveredServices = 0;
        ScanNodeForServices(GetTree().CurrentScene, container, ref discoveredServices);

        if (EnableDebugLogging)
            ILog.Print($"AutoServiceProvider discovered {discoveredServices} services");
    }

    public override void _Ready()
    {
        AddToGroup("service_providers");
    }

    private void ScanNodeForServices(Node node, IServiceContainer container, ref int discoveredCount)
    {
        var serviceAttribute = ServiceDiscovery.AttributeOf(node.GetType());
        if (serviceAttribute != null)
        {
            RegisterNodeAsService(node, serviceAttribute, container);
            discoveredCount++;
        }

        foreach (Node child in node.GetChildren())
            ScanNodeForServices(child, container, ref discoveredCount);
    }

    private void RegisterNodeAsService(Node node, ServiceAttribute attribute, IServiceContainer container)
    {
        var nodeType = node.GetType();
        var serviceTypes = ServiceDiscovery.ServiceTypesOf(nodeType, attribute);

        foreach (var serviceType in serviceTypes)
        {
            container.RegisterSingleton(serviceType, node);

            if (EnableDebugLogging)
                ILog.Print($"Registered {nodeType.Name} as {serviceType.Name}");
        }

        if (ServiceDiscovery.RegistersConcreteType(nodeType, serviceTypes))
            container.RegisterSingleton(nodeType, node);
    }
}
