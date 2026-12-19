using Compze.DependencyInjection._internal;
using Compze.DependencyInjection.Abstractions;

namespace Compze.DependencyInjection;

/// <summary>Resolves services through a pair of functions supplied by a container adapter.</summary>
public sealed class ServiceResolver(Func<Type, object> resolve, Func<Type, IEnumerable<object>> resolveSet) : IServiceResolver
{
   readonly Func<Type, object> _resolve = resolve;
   readonly Func<Type, IEnumerable<object>> _resolveSet = resolveSet;
   readonly ComponentSetExclusivityGuard? _componentSetExclusivity;

   internal ServiceResolver(ComponentSetExclusivityGuard componentSetExclusivity, Func<Type, object> resolve, Func<Type, IEnumerable<object>> resolveSet)
      : this(resolve, resolveSet) => _componentSetExclusivity = componentSetExclusivity;

   /// <summary>Resolves a singular service.</summary>
   public object Resolve(Type serviceType)
   {
      _componentSetExclusivity?.AssertCanResolve(serviceType);
      return _resolve(serviceType);
   }

   /// <inheritdoc/>
   public IEnumerable<object> ResolveSet(Type serviceType)
   {
      _componentSetExclusivity?.AssertCanResolveSet(serviceType);
      return _resolveSet(serviceType);
   }
}

/// <summary>Resolves services through the <see cref="ServiceResolver"/> of a single scope.</summary>
public sealed class ScopeResolver : IScopeResolver
{
   readonly ServiceResolver _resolver;

   /// <summary>Uses the supplied functions for the lifetime of the scope.</summary>
   public ScopeResolver(Func<Type, object> resolve, Func<Type, IEnumerable<object>> resolveSet)
      : this(new ServiceResolver(resolve, resolveSet)) {}

   internal ScopeResolver(ServiceResolver resolver) => _resolver = resolver;

   /// <inheritdoc cref="ServiceResolver.Resolve"/>
   public object Resolve(Type serviceType) => _resolver.Resolve(serviceType);

   /// <inheritdoc/>
   public IEnumerable<object> ResolveSet(Type serviceType) => _resolver.ResolveSet(serviceType);
}
