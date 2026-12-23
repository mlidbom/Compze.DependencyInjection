using Autofac;
using Compze.DependencyInjection._internal;
using Compze.DependencyInjection.Abstractions;
using Compze.Threading.Tasks;

namespace Compze.DependencyInjection.Autofac._internal;

sealed class AutofacContainer : DependencyInjectionContainer
{
   readonly IContainer _container;

   internal AutofacContainer(IContainer container, AutofacContainerBuilder builder)
      : base(builder)
   {
      _container = container;
      DisposalRequirements = container.Resolve<DisposalRequirements>();
   }

   protected override AutofacContainerBuilder CreateCloneContainerBuilder() => (AutofacContainerBuilder)base.CreateCloneContainerBuilder();

   public override AutofacContainerBuilder CreateChildContainerBuilder() => (AutofacContainerBuilder)base.CreateChildContainerBuilder();

   protected override bool IsRegisteredCore(Type serviceType) => _container.IsRegistered(serviceType);

   protected override object ResolveCore(Type serviceType) => _container.Resolve(serviceType);

   protected override IEnumerable<object> ResolveSetCore(Type serviceType) =>
      (IEnumerable<object>)_container.Resolve(typeof(IEnumerable<>).MakeGenericType(serviceType));

   protected override IScope BeginScopeCore()
   {
      var lifetimeScope = _container.BeginLifetimeScope();
      var scopeResolver = lifetimeScope.Resolve<ScopeResolver>();
      return new Scope<ILifetimeScope>(scopeResolver, lifetimeScope, lifetimeScope.Resolve<DisposalRequirements>(), PendingScopeDisposals);
   }

   ///<summary>The Autofac container underneath the container, for the generic host's integration.</summary>
   internal IContainer UnderlyingContainer => _container;

   protected override void DisposeComponents() => _container.Dispose();

   protected override async ValueTask DisposeComponentsAsync() => await _container.DisposeAsync().caf();

   protected override ContainerBuilder CreateConcreteBuilder() => new AutofacContainerBuilder();
}
