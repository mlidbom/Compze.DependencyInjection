using Compze.DependencyInjection.Abstractions;

namespace Compze.DependencyInjection._internal;

///<summary>Resolves through a container adapter's functions, once <see cref="ComponentSetExclusivityGuard"/> has checked that a<br/>
/// singular service is resolved through <see cref="Resolve"/> and a component set through <see cref="ResolveSet"/>.</summary>
sealed class ServiceResolver : IServiceResolver
{
   readonly ComponentSetExclusivityGuard _componentSetExclusivity;
   readonly Func<Type, object> _resolve;
   readonly Func<Type, IEnumerable<object>> _resolveSet;

   internal ServiceResolver(ComponentSetExclusivityGuard componentSetExclusivity, Func<Type, object> resolve, Func<Type, IEnumerable<object>> resolveSet)
   {
      _componentSetExclusivity = componentSetExclusivity;
      _resolve = resolve;
      _resolveSet = resolveSet;
   }

   public object Resolve(Type serviceType)
   {
      _componentSetExclusivity.AssertCanResolve(serviceType);
      return _resolve(serviceType);
   }

   public IEnumerable<object> ResolveSet(Type serviceType)
   {
      _componentSetExclusivity.AssertCanResolveSet(serviceType);
      return _resolveSet(serviceType);
   }
}
