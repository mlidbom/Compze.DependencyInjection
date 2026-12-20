using Compze.DependencyInjection.Abstractions;
using Compze.DependencyInjection.Microsoft;
using Compze.DependencyInjection.Specifications.Infrastructure;
using Compze.Must;
using Compze.xUnitBDD;

namespace Compze.DependencyInjection.Specifications.Component_resolution.When_a_concrete_builder_builds_a_container;

///<summary>The container is typed as the <see cref="MicrosoftContainer"/> that <see cref="MicrosoftContainerBuilder.Build"/> returns.</summary>
public class A_MicrosoftContainerBuilder : SpecificationBase
{
   readonly MicrosoftContainer _container;
   readonly IScope _scope;

   public A_MicrosoftContainerBuilder()
   {
      var builder = new MicrosoftContainerBuilder();
      TestRegistrations.RegisterASingletonAndAScopedComponent(builder.Registrar);
      _container = builder.Build();
      _scope = _container.ScopeFactory.BeginScope();
   }

   [XF] public void its_RootResolver_resolves_a_singleton() =>
      _container.RootResolver.Resolve<ISingletonComponent>().Must().BeAssignableTo<SingletonComponent>();

   [XF] public void a_scope_its_ScopeFactory_begins_resolves_a_scoped_component() =>
      _scope.Resolver.Resolve<IScopedComponent>().Must().BeAssignableTo<ScopedComponent>();

   protected override void DisposeInternal()
   {
      _scope.Dispose();
      _container.Dispose();
   }
}
