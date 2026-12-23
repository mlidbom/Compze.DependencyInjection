using Compze.DependencyInjection.Abstractions;
using Compze.DependencyInjection.Specifications.Infrastructure;
using Compze.Must;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Compze.DependencyInjection.Specifications.Missing_services;

///<summary><see cref="IDependencyInjectionContainer.FindMissingServices"/> in a container that a generic host adds services of its<br/>
/// own to: they are in the underlying container, with no <see cref="ComponentRegistration"/>.</summary>
public class When_finding_missing_services_in_a_generic_hosts_container
{
   [DependencyInjectionContainerMatrix] public void none_are_found_for_a_component_that_depends_on_services_of_the_host()
   {
      using var host = BuildHost();
      var container = host.Services.GetRequiredService<IDependencyInjectionContainer>();

      container.FindMissingServices(typeof(HostServicesConsumer)).Must().BeEmpty();
      container.RootResolver.Resolve<HostServicesConsumer>().Must().NotBeNull();
   }

   [DependencyInjectionContainerMatrix] public void a_service_that_neither_the_host_nor_Compze_registers_is_found()
   {
      using var host = BuildHost();

      host.Services.GetRequiredService<IDependencyInjectionContainer>()
          .FindMissingServices(typeof(INowhereRegistered)).Single().ServiceType.Must().Be(typeof(INowhereRegistered));
   }

   ///<summary>The parent created the singleton already, so the child needs none of its dependencies, which here only the parent has.</summary>
   [DependencyInjectionContainerMatrix] public void none_are_found_in_a_child_container_for_a_singleton_of_its_parent_that_depends_on_services_of_the_host()
   {
      using var host = BuildHost();
      using var child = host.Services.GetRequiredService<IDependencyInjectionContainer>().CreateChildContainerBuilder().Build();

      child.FindMissingServices(typeof(IHostEnvironment)).Single().ServiceType.Must().Be(typeof(IHostEnvironment));
      child.FindMissingServices(typeof(HostServicesConsumer)).Must().BeEmpty();
      child.RootResolver.Resolve<HostServicesConsumer>().Must().NotBeNull();
   }

   static IHost BuildHost()
   {
      var containerBuilder = DependencyInjectionContainerFactory.CreateContainerBuilder();
      containerBuilder.Registrar.Register(
         Singleton.For<HostServicesConsumer>()
                  .CreatedBy((IHostEnvironment _, ILogger<HostServicesConsumer> _) => new HostServicesConsumer()));

      var hostBuilder = new HostBuilder();
      DependencyInjectionContainerFactory.UseAsServiceProviderFor(containerBuilder, hostBuilder);
      return hostBuilder.Build();
   }

   class HostServicesConsumer;

   interface INowhereRegistered;
}
