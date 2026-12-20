using Compze.DependencyInjection.Abstractions;

namespace Compze.DependencyInjection._internal;

///<summary>A scope's <see cref="IScopeResolver"/>: resolves through the <see cref="ServiceResolver"/> of that one scope.</summary>
sealed class ScopeResolver(ServiceResolver resolver) : IScopeResolver
{
   readonly ServiceResolver _resolver = resolver;

   public object Resolve(Type serviceType) => _resolver.Resolve(serviceType);

   public IEnumerable<object> ResolveSet(Type serviceType) => _resolver.ResolveSet(serviceType);
}
