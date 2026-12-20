using Compze.DependencyInjection.Specifications.Infrastructure;
using Compze.Must;


namespace Compze.DependencyInjection.Specifications.Cloning.When_cloning_a_container;

public class Delegated_singletons
{
   [DependencyInjectionContainerMatrix]
   public void Delegated_singleton_is_same_instance_in_source_and_clone()
   {
      var sourceBuilder = DependencyInjectionContainerFactory.CreateContainerBuilder();
      sourceBuilder.Registrar.Register(
         Singleton.For<ISingletonService>().DelegateToParentServiceLocatorWhenCloning()
                  .CreatedBy(() => new SingletonService()));

      using var source = sourceBuilder.Build();
      using var clone = source.CreateCloneContainerBuilder().Build();

      var sourceInstance = source.RootResolver.Resolve<ISingletonService>();
      var cloneInstance = clone.RootResolver.Resolve<ISingletonService>();

      cloneInstance.Must().Be(sourceInstance);
   }

   [DependencyInjectionContainerMatrix]
   public void Delegated_singleton_is_available_in_clone_scope()
   {
      var sourceBuilder = DependencyInjectionContainerFactory.CreateContainerBuilder();
      sourceBuilder.Registrar.Register(
         Singleton.For<ISingletonService>().DelegateToParentServiceLocatorWhenCloning()
                  .CreatedBy(() => new SingletonService()));

      using var source = sourceBuilder.Build();
      using var clone = source.CreateCloneContainerBuilder().Build();
      using var scope1 = clone.ScopeFactory.BeginScope();
      scope1.Resolver.Resolve<ISingletonService>().Must().NotBeNull();
   }

   [DependencyInjectionContainerMatrix]
   public void Non_delegated_singleton_depending_on_delegated_singleton_resolves_correctly_in_clone()
   {
      var sourceBuilder = DependencyInjectionContainerFactory.CreateContainerBuilder();
      sourceBuilder.Registrar.Register(
         Singleton.For<IDelegatedDependency>().DelegateToParentServiceLocatorWhenCloning()
                  .CreatedBy(() => new DelegatedDependency()),
         Singleton.For<ISingletonService>()
                  .CreatedBy((IDelegatedDependency dep) => new SingletonWithDelegatedDep(dep)));

      using var source = sourceBuilder.Build();
      using var clone = source.CreateCloneContainerBuilder().Build();

      var sourceDepInstance = source.RootResolver.Resolve<IDelegatedDependency>();
      using var scope2 = clone.ScopeFactory.BeginScope();
      var cloneService = scope2.Resolver.Resolve<ISingletonService>();
      cloneService.Must().NotBeNull();

      var cloneDepInstance = scope2.Resolver.Resolve<IDelegatedDependency>();
      cloneDepInstance.Must().Be(sourceDepInstance);
   }

   [DependencyInjectionContainerMatrix]
   public void Singleton_factory_counter_in_clone_is_called_exactly_once()
   {
      var factoryCallCount = 0;

      var sourceBuilder = DependencyInjectionContainerFactory.CreateContainerBuilder();
      sourceBuilder.Registrar.Register(
         Singleton.For<ISingletonService>().CreatedBy(() =>
         {
            Interlocked.Increment(ref factoryCallCount);
            return new SingletonService();
         }));

      using var source = sourceBuilder.Build();
      using var clone = source.CreateCloneContainerBuilder().Build();

      clone.RootResolver.Resolve<ISingletonService>();
      clone.RootResolver.Resolve<ISingletonService>();

      using var scope3 = clone.ScopeFactory.BeginScope();
      scope3.Resolver.Resolve<ISingletonService>();

      factoryCallCount.Must().Be(1);
   }
}

interface IDelegatedDependency;
class DelegatedDependency : IDelegatedDependency;

class SingletonWithDelegatedDep(IDelegatedDependency dep) : ISingletonService
{
   // ReSharper disable once UnusedMember.Global
   public IDelegatedDependency Dep { get; } = dep;
}
