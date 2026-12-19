using Compze.Contracts;

namespace Compze.DependencyInjection;

/// <summary>
/// The Resolve/ResolveSet exclusivity check shared by every DI container adapter's <see cref="ServiceResolver"/> and
/// <see cref="ScopeResolver"/> wiring — see <see cref="ComponentRegistration.IsComponentSetMember"/> for what it enforces.
/// </summary>
/// <remarks>
/// For container adapters. Application code uses <see cref="Abstractions.IServiceResolver.Resolve"/> and
/// <see cref="Abstractions.IServiceResolver.ResolveSet"/> through its resolver.
/// </remarks>
public static class ComponentSetExclusivityGuard
{
   //refactor: Both adapters now have access to internals. Consider moving DependencyInjection.ComponentSetExclusivityGuard
   //   to _internal when a breaking API change is appropriate.
   public static object Resolve(Type serviceType, IReadOnlySet<Type> componentSetServiceTypes, Func<Type, object> resolve)
   {
      Contract.State.Assert(!componentSetServiceTypes.Contains(serviceType),
         $"Service type '{serviceType.FullName}' is registered as a component set member — resolve it via ResolveSet instead of Resolve.");
      return resolve(serviceType);
   }

   public static IEnumerable<object> ResolveSet(Type serviceType, IReadOnlySet<Type> singularServiceTypes, Func<Type, IEnumerable<object>> resolveSet)
   {
      Contract.State.Assert(!singularServiceTypes.Contains(serviceType),
         $"Service type '{serviceType.FullName}' is registered as a singular service — resolve it via Resolve instead of ResolveSet.");
      return resolveSet(serviceType);
   }
}
