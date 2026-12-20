using Compze.DependencyInjection.Abstractions;

namespace Compze.DependencyInjection.Specifications.Component_resolution.When_a_concrete_builder_builds_a_container;

interface ISingletonComponent;
class SingletonComponent : ISingletonComponent;

interface IScopedComponent;
class ScopedComponent : IScopedComponent;

static class TestRegistrations
{
   internal static void RegisterASingletonAndAScopedComponent(IComponentRegistrar registrar) =>
      registrar.Register(Singleton.For<ISingletonComponent>().CreatedBy(() => new SingletonComponent()),
                         Scoped.For<IScopedComponent>().CreatedBy(() => new ScopedComponent()));
}
