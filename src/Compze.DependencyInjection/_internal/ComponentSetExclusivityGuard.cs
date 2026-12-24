using Compze.Internals.Contracts;

namespace Compze.DependencyInjection._internal;

/// <summary>
/// Enforces <see cref="ComponentRegistration.IsComponentSetMember"/> for the root, scopes and component factories.
/// </summary>
sealed class ComponentSetExclusivityGuard
{
   readonly HashSet<Type> _componentSetServiceTypes = [];
   readonly HashSet<Type> _singularServiceTypes = [];

   internal ComponentSetExclusivityGuard(IReadOnlyList<ComponentRegistration> registrations)
   {
      foreach(var registration in registrations)
      {
         var serviceTypes = registration.IsComponentSetMember ? _componentSetServiceTypes : _singularServiceTypes;
         serviceTypes.UnionWith(registration.ServiceTypes);
      }
   }

   internal ServiceResolver CreateResolver(Func<Type, object> resolve, Func<Type, IEnumerable<object>> resolveSet) =>
      new(this, resolve, resolveSet);

   internal void AssertCanResolve(Type serviceType) =>
      Contract.State.Assert(!_componentSetServiceTypes.Contains(serviceType),
         $"Service type '{serviceType.FullName}' is registered as a component set member — resolve it via ResolveSet instead of Resolve.");

   internal void AssertCanResolveSet(Type serviceType) =>
      Contract.State.Assert(!_singularServiceTypes.Contains(serviceType),
         $"Service type '{serviceType.FullName}' is registered as a singular service — resolve it via Resolve instead of ResolveSet.");
}
