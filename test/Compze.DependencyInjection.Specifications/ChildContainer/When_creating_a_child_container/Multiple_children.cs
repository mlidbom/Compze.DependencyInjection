using Compze.DependencyInjection.Specifications.Infrastructure;
using Compze.Must;


namespace Compze.DependencyInjection.Specifications.ChildContainer.When_creating_a_child_container;

public class Multiple_children
{
   [DependencyInjectionContainerMatrix]
   public void parent_can_create_multiple_children()
   {
      var parentBuilder = DependencyInjectionContainerFactory.CreateContainerBuilder();
      parentBuilder.Registrar.Register(Singleton.For<ISingletonService>().CreatedBy(() => new SingletonService()));

      using var parent = parentBuilder.Build();
      using var child1 = parent.CreateChildContainerBuilder().Build();
      using var child2 = parent.CreateChildContainerBuilder().Build();

      var parentInstance = parent.RootResolver.Resolve<ISingletonService>();
      var child1Instance = child1.RootResolver.Resolve<ISingletonService>();
      var child2Instance = child2.RootResolver.Resolve<ISingletonService>();

      // All resolve to the same parent singleton
      child1Instance.Must().Be(parentInstance);
      child2Instance.Must().Be(parentInstance);
   }

   [DependencyInjectionContainerMatrix]
   public void children_have_independent_scoped_instances()
   {
      var parentBuilder = DependencyInjectionContainerFactory.CreateContainerBuilder();
      parentBuilder.Registrar.Register(Scoped.For<IScopedService>().CreatedBy(() => new ScopedService()));

      using var parent = parentBuilder.Build();
      using var child1 = parent.CreateChildContainerBuilder().Build();
      using var child2 = parent.CreateChildContainerBuilder().Build();

      IScopedService child1Instance;
      IScopedService child2Instance;

      {
         using var scope1 = child1.ScopeFactory.BeginScope();
         child1Instance = scope1.Resolver.Resolve<IScopedService>();
      }

      {
         using var scope2 = child2.ScopeFactory.BeginScope();
         child2Instance = scope2.Resolver.Resolve<IScopedService>();
      }

      child1Instance.Must().NotBe(child2Instance);
   }
}
