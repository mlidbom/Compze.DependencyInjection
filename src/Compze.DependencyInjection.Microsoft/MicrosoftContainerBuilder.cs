using Compze.DependencyInjection._internal;
using Compze.DependencyInjection.Abstractions;
using Compze.DependencyInjection.Microsoft._private.SystemBX.LinqBX;
using Microsoft.Extensions.DependencyInjection;
using Compze.DependencyInjection.Microsoft._private;

namespace Compze.DependencyInjection.Microsoft;

public sealed class MicrosoftContainerBuilder : ContainerBuilder, IMicrosoftBuilderInternals
{
   readonly IServiceCollection _services = new ServiceCollection();

   public override MicrosoftContainer Build(ContainerOptions? options = null) => (MicrosoftContainer)base.Build(options);

   protected override void RegisterInContainer(ComponentRegistration[] registrations)
   {
      var guard = ComponentSetExclusivity;
      _services.AddScoped(_ => new DisposalRequirements());
      _services.AddScoped(serviceProvider => new ScopeResolver(GuardedServiceResolver(serviceProvider)));
      _services.AddScoped<IScopeResolver>(serviceProvider => serviceProvider.GetRequiredService<ScopeResolver>());

      foreach(var registration in registrations)
      {
         if(registration.InstantiationSpec.SingletonInstance is {} instance)
         {
            // A factory would make Microsoft DI capture the caller's instance for disposal.
            registration.ServiceTypes.ForEach(serviceType => _services.AddSingleton(serviceType, instance));
            continue;
         }

         var firstServiceType = registration.ServiceTypes.First();
         var lifetime = registration.Lifestyle.AsServiceLifetime();

         _services.Add(new ServiceDescriptor(firstServiceType, CreateComponent, lifetime));

         object CreateComponent(IServiceProvider provider)
         {
            IServiceResolver resolver = registration.Lifestyle == Lifestyle.Scoped
                                           ? provider.GetRequiredService<ScopeResolver>()
                                           : GuardedServiceResolver(provider);
            var factory = registration.InstantiationSpec;
            if(factory.FactoryDeclaresAsyncOnlyComponent)
               provider.GetRequiredService<MicrosoftContainer>().RequirementsOf(provider).AssertCanCreate(factory.FactoryMethodReturnType);
            var component = factory.RunFactoryMethod(resolver);
            if(component is IAsyncDisposable asyncOnly and not IDisposable)
               provider.GetRequiredService<MicrosoftContainer>().RequirementsOf(provider).RequiresAsyncDisposal(asyncOnly);
            return component;
         }

         // Microsoft DI 11 disposes a shared factory result once, even when several service types resolve it.
         foreach(var serviceType in registration.ServiceTypes.Skip(1))
         {
            _services.Add(new ServiceDescriptor(serviceType, serviceProvider => serviceProvider.GetRequiredService(firstServiceType), lifetime));
         }
      }

      ServiceResolver GuardedServiceResolver(IServiceProvider serviceProvider) =>
         guard.CreateResolver(serviceProvider.GetRequiredService, serviceType => serviceProvider.GetServices(serviceType).Cast<object>());
   }

   protected override DependencyInjectionContainer BuildInternal() =>
      new MicrosoftContainer(this, container =>
      {
         //Registered as instances, which the service provider never disposes: disposing the container disposes the service
         //provider, never the other way around, as in the Autofac adapter.
         _services.AddSingleton<IDependencyInjectionContainer>(container);
         _services.AddSingleton<IRootResolver>(container);
         _services.AddSingleton<IScopeFactory>(container);
         _services.AddSingleton(container);
         return _services.BuildServiceProvider(new ServiceProviderOptions
         {
            ValidateScopes = !Options.AllowScopedResolutionFromRoot
         });
      });
   IServiceCollection IMicrosoftBuilderInternals.ServiceCollection => _services;
}
