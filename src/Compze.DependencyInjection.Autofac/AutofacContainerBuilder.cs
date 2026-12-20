using Autofac;
using Autofac.Builder;
using Compze.DependencyInjection._internal;
using Compze.DependencyInjection.Abstractions;
using Compze.DependencyInjection.Autofac._internal;
using Compze.DependencyInjection.Autofac._private;

namespace Compze.DependencyInjection.Autofac;

public sealed class AutofacContainerBuilder : ContainerBuilder
{
   readonly global::Autofac.ContainerBuilder _containerBuilder = new();

   internal override void RegisterInContainer(ComponentRegistration[] registrations)
   {
      var guard = ComponentSetExclusivity;
      var allowScopedResolutionFromRoot = Options.AllowScopedResolutionFromRoot;
      _containerBuilder.Register(componentContext => new ScopeResolver(LifetimeStableResolver(componentContext)))
                       .InstancePerLifetimeScope();
      _containerBuilder.Register(componentContext => (IScopeResolver)componentContext.Resolve<ScopeResolver>())
                       .As<IScopeResolver>()
                       .InstancePerLifetimeScope();
      ComponentDisposal.RegisterIn(_containerBuilder);

      foreach(var registration in registrations)
      {
         var serviceTypes = registration.ServiceTypes.ToArray();
         var factory = registration.InstantiationSpec;

         switch(registration.Lifestyle)
         {
            case Lifestyle.Singleton:
               if(factory.SingletonInstance is {} instance)
               {
                  foreach(var serviceType in serviceTypes)
                     _containerBuilder.RegisterInstance(instance).As(serviceType).ExternallyOwned();
               } else
               {
                  RegisterComponentThatCompzeDisposes(factory, CreateComponent)
                    .As(serviceTypes)
                    .SingleInstance();
               }

               break;
            case Lifestyle.Scoped:
               RegisterComponentThatCompzeDisposes(factory, componentContext =>
                  {
                     if(!allowScopedResolutionFromRoot)
                     {
                        var currentScope = componentContext.Resolve<ILifetimeScope>();
                        if(currentScope.Tag is "root")
                           throw new InvalidOperationException(
                              $"Cannot resolve scoped service '{serviceTypes[0].FullName}' from the root container. "
                              + "Scoped services must be resolved within a scope. Call BeginScope() first, or set "
                              + "ContainerOptions.AllowScopedResolutionFromRoot to opt into the broken-by-design behavior.");
                     }

                     return factory.RunFactoryMethod(componentContext.Resolve<ScopeResolver>());
                  })
                 .As(serviceTypes)
                 .InstancePerLifetimeScope();
               break;
            case Lifestyle.TrackedTransient:
               RegisterComponentThatCompzeDisposes(factory, CreateComponent)
                 .As(serviceTypes)
                 .InstancePerDependency();
               break;
            default:
               throw new ArgumentOutOfRangeException(nameof(registrations), registration.Lifestyle, $"Unsupported lifestyle: {registration.Lifestyle}");
         }

         object CreateComponent(IComponentContext componentContext) => factory.RunFactoryMethod(LifetimeStableResolver(componentContext));
      }

      ServiceResolver LifetimeStableResolver(IComponentContext componentContext)
      {
         // A component may use its resolver after this resolution ends and the Autofac.IComponentContext expires.
         var scope = componentContext.Resolve<ILifetimeScope>();
         return guard.CreateResolver(scope.Resolve, serviceType => ResolveAll(scope, serviceType));
      }
   }

   ///<summary>
   /// Registers a component that <paramref name="createComponent"/> creates, and that Compze, not Autofac, disposes when its lifetime<br/>
   /// scope is disposed: through the scope's <see cref="ComponentDisposal"/>, which disposes them all even when some fail to dispose.
   ///</summary>
   IRegistrationBuilder<object, SimpleActivatorData, SingleRegistrationStyle> RegisterComponentThatCompzeDisposes(InstantiationSpec factory, Func<IComponentContext, object> createComponent) =>
      _containerBuilder.Register(componentContext =>
                        {
                           if(factory.FactoryDeclaresAsyncOnlyComponent)
                              componentContext.Resolve<DisposalRequirements>().AssertCanCreate(factory.FactoryMethodReturnType);
                           var component = createComponent(componentContext);
                           ComponentDisposal.DisposeWithItsLifetimeScope(component, componentContext);
                           return component;
                        })
                       .ExternallyOwned();

   static IEnumerable<object> ResolveAll(IComponentContext componentContext, Type serviceType) =>
      (IEnumerable<object>)componentContext.Resolve(typeof(IEnumerable<>).MakeGenericType(serviceType));

   internal override DependencyInjectionContainer BuildInternal()
   {
      // Auto-register intrinsic container types via closures that will be filled after build
      AutofacContainer builtContainer = null!;
      // ReSharper disable AccessToModifiedClosure
      _containerBuilder.Register(_ => (IDependencyInjectionContainer)builtContainer).As<IDependencyInjectionContainer>().SingleInstance().ExternallyOwned();
      _containerBuilder.Register(_ => builtContainer.RootResolver).As<IRootResolver>().SingleInstance().ExternallyOwned();
      _containerBuilder.Register(_ => builtContainer.ScopeFactory).As<IScopeFactory>().SingleInstance().ExternallyOwned();
      _containerBuilder.Register(_ => builtContainer).SingleInstance().ExternallyOwned();
      // ReSharper restore AccessToModifiedClosure
      var container = _containerBuilder.Build();
      builtContainer = new AutofacContainer(container, this);
      return builtContainer;
   }
   ///<summary>The Autofac container builder the container is built from, for the generic host's integration.</summary>
   internal global::Autofac.ContainerBuilder UnderlyingBuilder => _containerBuilder;
}
