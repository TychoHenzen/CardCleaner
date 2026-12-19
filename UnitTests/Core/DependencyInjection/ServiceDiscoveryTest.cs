using System;
using System.Linq;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Core.Interfaces;
using IServiceProvider = CardCleaner.Scripts.Core.Interfaces.IServiceProvider;

namespace CardCleaner.Tests.Core.DependencyInjection;

[TestSuite]
public class ServiceDiscoveryTest
{
    [TestCase]
    public void ATypeWithoutTheAttributeIsNoService()
    {
        Assertions.AssertThat(ServiceDiscovery.AttributeOf(typeof(PlainClass))).IsNull();
    }

    [TestCase]
    public void AServiceRegistersUnderTheTypesTheAttributeNames()
    {
        var attribute = ServiceDiscovery.AttributeOf(typeof(NamedService))!;

        var types = ServiceDiscovery.ServiceTypesOf(typeof(NamedService), attribute);

        Assertions.AssertThat(types.SequenceEqual(new[] { typeof(IFirst) })).IsTrue();
        Assertions.AssertBool(ServiceDiscovery.RegistersConcreteType(typeof(NamedService), types)).IsTrue();
    }

    [TestCase]
    public void AServiceWithNoNamedTypesRegistersUnderItsInterfacesExceptTheProviderAndTheEngines()
    {
        var attribute = ServiceDiscovery.AttributeOf(typeof(InterfaceService))!;

        var types = ServiceDiscovery.ServiceTypesOf(typeof(InterfaceService), attribute);

        Assertions.AssertThat(types.OrderBy(t => t.Name).Select(t => t.Name).ToArray())
            .IsEqual(new[] { nameof(IFirst), nameof(ISecond) });
    }

    [TestCase]
    public void ANodeAlreadyNamedAmongItsTypesIsNotRegisteredTwice()
    {
        var attribute = ServiceDiscovery.AttributeOf(typeof(SelfNamedService))!;

        var types = ServiceDiscovery.ServiceTypesOf(typeof(SelfNamedService), attribute);

        Assertions.AssertBool(ServiceDiscovery.RegistersConcreteType(typeof(SelfNamedService), types)).IsFalse();
    }

    [TestCase]
    public void OnlyTheDebugLoggingSettingRevertsToADefault()
    {
        Assertions.AssertThat(ServiceDiscovery.DefaultFor("EnableDebugLogging")).IsEqual(true);
        Assertions.AssertThat(ServiceDiscovery.DefaultFor("Name")).IsNull();
    }

    public interface IFirst;

    public interface ISecond;

    public sealed class PlainClass;

    [Service(typeof(IFirst))]
    public sealed class NamedService : IFirst, ISecond;

    [Service]
    public sealed class InterfaceService : IFirst, ISecond, IServiceProvider
    {
        public void RegisterServices(IServiceContainer container) => throw new NotSupportedException();
    }

    [Service(typeof(SelfNamedService))]
    public sealed class SelfNamedService;
}
