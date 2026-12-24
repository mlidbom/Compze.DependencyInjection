using Compze.DependencyInjection.Abstractions;
using Compze.DependencyInjection._private;
using Compze.DependencyInjection._private.SystemBX.LinqBX;
using Compze.Internals.Contracts;
using Compze.SystemBX;
using Compze.Threading.Tasks;

namespace Compze.DependencyInjection._internal;

///<summary>What every container adapter's <see cref="IDependencyInjectionContainer"/> has in common: its resolver and scope factory,<br/>
/// its clones and children, and its disposal. An adapter supplies its container's own resolution, scopes and disposal.</summary>
abstract class DependencyInjectionContainer : IDependencyInjectionContainer
{
   readonly RegisteredComponents _registrations;

   internal DependencyInjectionContainer(ContainerBuilder builder)
   {
      _registrations = builder.RegisteredComponents();
      RootResolver = new RootResolver(builder.ComponentSetExclusivity.CreateResolver(ResolveCore, ResolveSetCore));
      ScopeFactory = new ScopeFactory(BeginScopeCore);
   }

   /// <inheritdoc/>
   public IRootResolver RootResolver { get; }

   /// <inheritdoc/>
   public IScopeFactory ScopeFactory { get; }

   /// <inheritdoc/>
   public IReadOnlyCollection<MissingService> FindMissingServices(Type serviceType) =>
      new MissingServiceSearch(_registrations, IsRegisteredCore).Run(serviceType);

   /// <summary>Whether the concrete container itself has a registration of <paramref name="serviceType"/>, wherever it comes from:<br/>
   /// Compze's registrations, what the container supplies by itself, or what a generic host added to it. Creates no component.</summary>
   protected abstract bool IsRegisteredCore(Type serviceType);

   /// <summary>The concrete container's own singular resolution, which <see cref="RootResolver"/> calls once it has checked that<br/>
   /// <paramref name="serviceType"/> is not the service type of a component set.</summary>
   protected abstract object ResolveCore(Type serviceType);

   /// <summary>The concrete container's own component set resolution, which <see cref="RootResolver"/> calls once it has checked<br/>
   /// that <paramref name="serviceType"/> is not the service type of a singular service.</summary>
   protected abstract IEnumerable<object> ResolveSetCore(Type serviceType);

   /// <summary>Begins a scope of the concrete container, for <see cref="ScopeFactory"/>.</summary>
   protected abstract IScope BeginScopeCore();

   IContainerBuilder IDependencyInjectionContainer.CreateCloneContainerBuilder() => CreateCloneContainerBuilder();

   protected virtual ContainerBuilder CreateCloneContainerBuilder()
   {
      var cloneBuilder = CreateConcreteBuilder();
      cloneBuilder.IsClone = true;

      RegistrationsToCopy()
        .ForEach(action: registration => cloneBuilder.Registrar.Register(registration.CreateCloneRegistration(RootResolver)));

      return cloneBuilder;
   }

   ///<summary>The registrations a clone or a child container copies: all but the defaults the container supplied itself, which it<br/>
   /// supplies again when it is built, unless a registration of its own supplies the service.</summary>
   IEnumerable<ComponentRegistration> RegistrationsToCopy() => _registrations.Where(it => !it.IsSuppliedByTheContainerItself);

   IContainerBuilder IDependencyInjectionContainer.CreateChildContainerBuilder() => CreateChildContainerBuilder();

   public virtual ContainerBuilder CreateChildContainerBuilder()
   {
      var childBuilder = CreateConcreteBuilder();

      RegistrationsToCopy().Where(it => !it.IsComponentSetMember)
                    .ForEach(registration => childBuilder.Registrar.Register(registration.CreateChildRegistration(RootResolver)));

      RegistrationsToCopy().Where(it => it.IsComponentSetMember)
                    .GroupBy(it => it.ServiceTypes.Single())
                    .ForEach(RegisterComponentSetInChild);

      return childBuilder;

      void RegisterComponentSetInChild(IGrouping<Type, ComponentRegistration> setMembers)
      {
         if(setMembers.All(it => it.Lifestyle != Lifestyle.Singleton))
         {
            // Non-singleton set members follow the same child semantics as their singular counterparts: the registration is copied and the child creates fresh instances.
            setMembers.ForEach(member => childBuilder.Registrar.Register(member.CreateChildRegistration(RootResolver)));
            return;
         }

         if(setMembers.Any(it => it.Lifestyle != Lifestyle.Singleton))
            throw new InvalidOperationException(
               $"Component set '{setMembers.Key.FullName}' mixes {Lifestyle.Singleton} members with other lifestyles. "
             + "A child container fetches the parent's singleton set members through ResolveSet, which would also instantiate the set's non-singleton members from the root scope, "
             + "so such a set cannot cross into a child container. Register the set's members with a single lifestyle.");

         // Singleton set members delegate to the parent like every other singleton — same instances, not disposed by the child.
         // Singular resolution is forbidden for a component set's service type, so the parent's whole set is resolved once and
         // handed out one instance per member registration. Which instance lands on which member registration is unobservable —
         // the child's set contains exactly the parent's instances either way.
         var parentInstances = RootResolver.ResolveSet(setMembers.Key).ToList();
         var memberRegistrations = setMembers.ToList();
         Contract.State.Assert(parentInstances.Count == memberRegistrations.Count,
            $"Component set '{setMembers.Key.FullName}' resolved {parentInstances.Count} instances for its {memberRegistrations.Count} member registrations.");

         memberRegistrations.Zip(parentInstances)
                            .ForEach(pair => childBuilder.Registrar.Register(pair.First.CreateChildRegistrationDelegatingToParentInstance(pair.Second)));
      }
   }

   protected abstract ContainerBuilder CreateConcreteBuilder();

   ///<summary>The asynchronous disposals of the scopes of synchronous runs, which this container finishes before it disposes its<br/>
   /// components.</summary>
   internal PendingScopeDisposals PendingScopeDisposals { get; } = new();

   internal DisposalRequirements DisposalRequirements { get; init; } = new();

   bool _disposalHasBegun;

   ///<summary>Disposes components on the calling thread. If a component requires asynchronous disposal, or the asynchronous disposal<br/>
   /// of a synchronous run's scope is still running, throws <see cref="InvalidOperationException"/> before disposing anything. Use<br/>
   /// <see cref="DisposeAsync"/> to dispose them. Disposing a disposed container does nothing.</summary>
   public void Dispose()
   {
      if(_disposalHasBegun) return;
      DisposalRequirements.AssertCanDisposeSynchronously();
      PendingScopeDisposals.CloseForSynchronousDisposal();
      _disposalHasBegun = true;

      FailureGatherer.RunEach(BothTheScopesAndTheComponentsFailedToDispose,
                              PendingScopeDisposals.ThrowWhatTheyFailedOn,
                              //review-naming: DisposeComponents and DisposeComponentsAsync, new protected abstract members that a container
                              //   adapter implements instead of overriding Dispose and DisposeAsync (2026-12-08).
                              DisposeComponents);
   }

   ///<summary>Disposes the container, as <see cref="IDependencyInjectionContainer"/> says. First it finishes the asynchronous disposals<br/>
   /// of the scopes of synchronous runs, whose components may depend on its own: it may then go on disposing on the thread that the<br/>
   /// last of them completed on. Disposing a disposed container does nothing.</summary>
   ///<remarks>A scope's failure to dispose doesn't keep the components from being disposed: it is thrown afterwards, with the<br/>
   /// failures to dispose them, if any, in an <see cref="AggregateException"/>.</remarks>
   public async ValueTask DisposeAsync()
   {
      if(_disposalHasBegun) return;
      _disposalHasBegun = true;

      await FailureGatherer.RunEachAsync(BothTheScopesAndTheComponentsFailedToDispose,
                                         PendingScopeDisposals.FinishAsync,
                                         //review-naming: DisposeComponentsAsync, as DisposeComponents in Dispose.
                                         () => DisposeComponentsAsync().AsTask()).caf();
   }

   const string BothTheScopesAndTheComponentsFailedToDispose = "The container failed both to finish disposing the scopes of synchronous runs, and to dispose its components.";

   ///<summary>Disposes every component the container created, as <see cref="IDependencyInjectionContainer"/> says: called once, by<br/>
   /// <see cref="Dispose"/>, after the scopes of synchronous runs have been disposed.</summary>
   protected abstract void DisposeComponents();

   ///<summary>Disposes every component the container created, as <see cref="IDependencyInjectionContainer"/> says: called once, by<br/>
   /// <see cref="DisposeAsync"/>, after the scopes of synchronous runs have been disposed.</summary>
   protected abstract ValueTask DisposeComponentsAsync();
}
