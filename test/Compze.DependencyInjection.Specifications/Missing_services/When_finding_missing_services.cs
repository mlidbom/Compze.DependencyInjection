using Compze.DependencyInjection.Abstractions;
using Compze.DependencyInjection.Specifications.Infrastructure;
using Compze.Must;
using static Compze.Must.MustActions;

namespace Compze.DependencyInjection.Specifications.Missing_services;

///<summary><see cref="IDependencyInjectionContainer.FindMissingServices"/> in a container that Compze builds alone. Here an<br/>
/// <see cref="OrderHandler"/> depends on an <see cref="IOrderRepository"/>, which depends on an <see cref="IConnection"/>.</summary>
public class When_finding_missing_services
{
   [DependencyInjectionContainerMatrix] public void none_are_found_when_everything_the_service_needs_is_registered()
   {
      using var container = Build(Scoped.For<OrderHandler>().CreatedBy((IOrderRepository _) => new OrderHandler()),
                                  Scoped.For<IOrderRepository>().CreatedBy((IConnection _) => new OrderRepository()),
                                  Singleton.For<IConnection>().CreatedBy(() => new Connection()));

      container.FindMissingServices(typeof(OrderHandler)).Must().BeEmpty();
   }

   [DependencyInjectionContainerMatrix] public void no_component_is_created()
   {
      var createdComponents = 0;
      using var container = Build(Singleton.For<OrderHandler>().CreatedBy((IOrderRepository _) => Created(new OrderHandler())),
                                  Singleton.For<IOrderRepository>().CreatedBy(() => Created(new OrderRepository())));

      container.FindMissingServices(typeof(OrderHandler));

      createdComponents.Must().Be(0);

      TComponent Created<TComponent>(TComponent component)
      {
         createdComponents++;
         return component;
      }
   }

   public class the_requested_service_is_found
   {
      [DependencyInjectionContainerMatrix] public void when_it_is_not_registered_as_the_only_type_in_the_path()
      {
         using var container = Build();

         var missing = container.FindMissingServices(typeof(IConnection)).Single();

         missing.ServiceType.Must().Be(typeof(IConnection));
         missing.DependencyPath.Must().SequenceEqual([typeof(IConnection)]);
         missing.IsComponentSetServiceType.Must().BeFalse();
         missing.ToString().Must().Be($"{typeof(IConnection)} is not registered.");
      }

      [DependencyInjectionContainerMatrix] public void when_it_is_the_service_type_of_a_component_set_and_says_so()
      {
         using var container = Build(Singleton.ForSet<IPlugin>().CreatedBy(() => new Plugin()));

         var missing = container.FindMissingServices(typeof(IPlugin)).Single();

         missing.ServiceType.Must().Be(typeof(IPlugin));
         missing.IsComponentSetServiceType.Must().BeTrue();
         missing.ToString().Must().Contain("IComponentSet<IPlugin>");
         Invoking(() => container.RootResolver.Resolve<IPlugin>()).Must().Throw<Exception>();
      }

      [DependencyInjectionContainerMatrix] public void when_it_is_an_IServiceResolver_of_a_service_registered_without_one()
      {
         using var container = Build(Singleton.For<IConnection>().CreatedBy(() => new Connection()));

         container.FindMissingServices(typeof(IServiceResolver<IConnection>)).Single().ServiceType.Must().Be(typeof(IServiceResolver<IConnection>));
         Invoking(() => container.RootResolver.Resolve<IServiceResolver<IConnection>>()).Must().Throw<Exception>();
      }
   }

   public class a_dependency_that_is_not_registered_is_found
   {
      [DependencyInjectionContainerMatrix] public void with_the_path_to_it_when_a_dependency_of_the_service_needs_it()
      {
         using var container = Build(Scoped.For<OrderHandler>().CreatedBy((IOrderRepository _) => new OrderHandler()),
                                     Scoped.For<IOrderRepository>().CreatedBy((IConnection _) => new OrderRepository()));

         var missing = container.FindMissingServices(typeof(OrderHandler)).Single();

         missing.ServiceType.Must().Be(typeof(IConnection));
         missing.DependencyPath.Must().SequenceEqual([typeof(OrderHandler), typeof(IOrderRepository), typeof(IConnection)]);
         missing.IsComponentSetServiceType.Must().BeFalse();
         missing.ToString().Must().Be($"{typeof(IConnection)} is not registered. Needed through: {typeof(OrderHandler)} -> {typeof(IOrderRepository)} -> {typeof(IConnection)}");
      }

      [DependencyInjectionContainerMatrix] public void beside_every_other_one()
      {
         using var container = Build(Singleton.For<TwoDependencies>().CreatedBy((IOrderRepository _, IConnection _) => new TwoDependencies()));

         container.FindMissingServices(typeof(TwoDependencies)).Select(it => it.ServiceType).ToHashSet()
                  .SetEquals([typeof(IOrderRepository), typeof(IConnection)]).Must().BeTrue();
      }

      [DependencyInjectionContainerMatrix] public void once_with_its_shortest_path_when_several_components_need_it()
      {
         using var container = Build(Singleton.For<TwoDependencies>().CreatedBy((IOrderRepository _, IConnection _) => new TwoDependencies()),
                                     Singleton.For<IOrderRepository>().CreatedBy((IConnection _) => new OrderRepository()));

         container.FindMissingServices(typeof(TwoDependencies)).Single().DependencyPath.Must().SequenceEqual([typeof(TwoDependencies), typeof(IConnection)]);
      }

      [DependencyInjectionContainerMatrix] public void when_the_service_is_requested_through_another_of_its_service_types()
      {
         using var container = Build(Singleton.For<IOrderRepository, OrderRepository>().CreatedBy((IConnection _) => new OrderRepository()));

         container.FindMissingServices(typeof(OrderRepository)).Single().DependencyPath.Must().SequenceEqual([typeof(OrderRepository), typeof(IConnection)]);
      }

      [DependencyInjectionContainerMatrix] public void when_the_components_that_need_it_depend_on_each_other_in_a_circle()
      {
         using var container = Build(Singleton.For<OrderHandler>().CreatedBy((IOrderRepository _) => new OrderHandler()),
                                     Singleton.For<IOrderRepository>().CreatedBy((OrderHandler _, IConnection _) => new OrderRepository()));

         container.FindMissingServices(typeof(OrderHandler)).Single().ServiceType.Must().Be(typeof(IConnection));
      }
   }

   public class none_are_found_for
   {
      [DependencyInjectionContainerMatrix] public void what_the_container_supplies_by_itself()
      {
         using var container = Build();

         foreach(var serviceType in (Type[])[typeof(IScopeResolver), typeof(IRootResolver), typeof(IScopeFactory), typeof(IDependencyInjectionContainer), typeof(TimeProvider)])
            container.FindMissingServices(serviceType).Must().BeEmpty();
      }

      [DependencyInjectionContainerMatrix] public void a_component_that_depends_on_what_the_container_supplies_by_itself()
      {
         using var container = Build(Scoped.For<object>().CreatedBy((IScopeResolver _, IRootResolver _, IScopeFactory _, IDependencyInjectionContainer _, TimeProvider _) => new object()));
         using var scope = container.ScopeFactory.BeginScope();

         container.FindMissingServices(typeof(object)).Must().BeEmpty();
         scope.Resolver.Resolve<object>().Must().NotBeNull();
      }

      [DependencyInjectionContainerMatrix] public void a_component_that_depends_on_a_component_set_with_no_members()
      {
         using var container = Build(Singleton.For<PluginConsumer>().CreatedBy((IComponentSet<IPlugin> _) => new PluginConsumer()));

         container.FindMissingServices(typeof(PluginConsumer)).Must().BeEmpty();
      }

      [DependencyInjectionContainerMatrix] public void a_component_that_depends_on_a_component_set_whose_member_can_not_be_resolved_as_the_component_itself_can()
      {
         using var container = Build(Singleton.For<PluginConsumer>().CreatedBy((IComponentSet<IPlugin> _) => new PluginConsumer()),
                                     Singleton.ForSet<IPlugin>().CreatedBy((IConnection _) => new Plugin()));

         container.FindMissingServices(typeof(PluginConsumer)).Must().BeEmpty();
         container.RootResolver.Resolve<PluginConsumer>().Must().NotBeNull();
      }

      [DependencyInjectionContainerMatrix] public void a_component_that_depends_on_an_IServiceResolver_of_a_service_that_can_not_be_resolved_as_the_component_itself_can()
      {
         using var container = Build(Singleton.For<DeferringHandler>().CreatedBy((IServiceResolver<IOrderRepository> _) => new DeferringHandler()),
                                     Singleton.For<IOrderRepository>().WithServiceResolver().CreatedBy((IConnection _) => new OrderRepository()));

         container.FindMissingServices(typeof(DeferringHandler)).Must().BeEmpty();
         container.RootResolver.Resolve<DeferringHandler>().Must().NotBeNull();
      }
   }

   public class in_a_clone_or_a_child_container
   {
      [DependencyInjectionContainerMatrix] public void a_dependency_that_its_source_lacks_is_found()
      {
         using var source = Build(Scoped.For<IOrderRepository>().CreatedBy((IConnection _) => new OrderRepository()));
         using var clone = source.CreateCloneContainerBuilder().Build();
         using var child = source.CreateChildContainerBuilder().Build();

         clone.FindMissingServices(typeof(IOrderRepository)).Single().ServiceType.Must().Be(typeof(IConnection));
         child.FindMissingServices(typeof(IOrderRepository)).Single().ServiceType.Must().Be(typeof(IConnection));
      }

      [DependencyInjectionContainerMatrix] public void a_dependency_that_only_the_child_registers_is_missing_in_its_parent_alone()
      {
         using var parent = Build(Scoped.For<IOrderRepository>().CreatedBy((IConnection _) => new OrderRepository()));
         var childBuilder = parent.CreateChildContainerBuilder();
         childBuilder.Registrar.Register(Singleton.For<IConnection>().CreatedBy(() => new Connection()));
         using var child = childBuilder.Build();

         child.FindMissingServices(typeof(IOrderRepository)).Must().BeEmpty();
         parent.FindMissingServices(typeof(IOrderRepository)).Single().ServiceType.Must().Be(typeof(IConnection));
      }

      [DependencyInjectionContainerMatrix] public void none_are_found_for_a_component_that_depends_on_a_singleton_of_its_source()
      {
         using var source = Build(Scoped.For<IOrderRepository>().CreatedBy((IConnection _) => new OrderRepository()),
                                  Singleton.For<IConnection>().CreatedBy(() => new Connection()));
         using var clone = source.CreateCloneContainerBuilder().Build();
         using var child = source.CreateChildContainerBuilder().Build();

         clone.FindMissingServices(typeof(IOrderRepository)).Must().BeEmpty();
         child.FindMissingServices(typeof(IOrderRepository)).Must().BeEmpty();
      }
   }

   static IDependencyInjectionContainer Build(params ComponentRegistration[] registrations)
   {
      var builder = DependencyInjectionContainerFactory.CreateContainerBuilder();
      builder.Registrar.Register(registrations);
      return builder.Build();
   }

   class OrderHandler;

   interface IOrderRepository;
   class OrderRepository : IOrderRepository;

   interface IConnection;
   class Connection : IConnection;

   class TwoDependencies;
   class DeferringHandler;

   interface IPlugin;
   class Plugin : IPlugin;
   class PluginConsumer;
}
