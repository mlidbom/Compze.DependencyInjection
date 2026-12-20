using Compze.DependencyInjection.Abstractions;
using Compze.DependencyInjection.Specifications.Infrastructure;
using Compze.Must;

namespace Compze.DependencyInjection.Specifications.Component_resolution;

///<summary>A container supplies its components with itself, its <see cref="IDependencyInjectionContainer.RootResolver"/> and its<br/>
/// <see cref="IDependencyInjectionContainer.ScopeFactory"/>, with no registration of them.</summary>
public class When_resolving_the_containers_own_services : SpecificationBase
{
   readonly IDependencyInjectionContainer _container = DependencyInjectionContainerFactory.CreateContainerBuilder().Build();

   [DependencyInjectionContainerMatrix] public void the_IDependencyInjectionContainer_is_the_container() =>
      _container.RootResolver.Resolve<IDependencyInjectionContainer>().Must().Be(_container);

   [DependencyInjectionContainerMatrix] public void the_IRootResolver_is_the_containers_RootResolver() =>
      _container.RootResolver.Resolve<IRootResolver>().Must().Be(_container.RootResolver);

   [DependencyInjectionContainerMatrix] public void the_IScopeFactory_is_the_containers_ScopeFactory() =>
      _container.RootResolver.Resolve<IScopeFactory>().Must().Be(_container.ScopeFactory);

   protected override void DisposeInternal() => _container.Dispose();
}
