using Compze.Contracts;

namespace Compze.DependencyInjection._internal;

/// <summary>
/// Enforces <see cref="ComponentRegistration.IsComponentSetMember"/> for the root, scopes and component factories.
/// </summary>
internal static class ComponentSetExclusivityGuard
{
   internal static object Resolve(Type serviceType, IReadOnlySet<Type> componentSetServiceTypes, Func<Type, object> resolve)
   {
      Contract.State.Assert(!componentSetServiceTypes.Contains(serviceType),
         $"Service type '{serviceType.FullName}' is registered as a component set member — resolve it via ResolveSet instead of Resolve.");
      return resolve(serviceType);
   }

   internal static IEnumerable<object> ResolveSet(Type serviceType, IReadOnlySet<Type> singularServiceTypes, Func<Type, IEnumerable<object>> resolveSet)
   {
      Contract.State.Assert(!singularServiceTypes.Contains(serviceType),
         $"Service type '{serviceType.FullName}' is registered as a singular service — resolve it via Resolve instead of ResolveSet.");
      return resolveSet(serviceType);
   }
}
