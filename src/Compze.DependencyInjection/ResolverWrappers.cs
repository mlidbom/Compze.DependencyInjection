using Compze.DependencyInjection._internal;
using Compze.DependencyInjection.Abstractions;

namespace Compze.DependencyInjection;

public sealed class ServiceResolver(Func<Type, object> resolve, Func<Type, IEnumerable<object>> resolveSet) : IServiceResolver
{
   readonly Func<Type, object> _resolve = resolve;
   readonly Func<Type, IEnumerable<object>> _resolveSet = resolveSet;
   public object Resolve(Type serviceType) => _resolve(serviceType);
   public IEnumerable<object> ResolveSet(Type serviceType) => _resolveSet(serviceType);
}

public sealed class ScopeResolver(Func<Type, object> resolve, Func<Type, IEnumerable<object>> resolveSet) : IScopeResolver
{
   readonly Func<Type, object> _resolve = resolve;
   readonly Func<Type, IEnumerable<object>> _resolveSet = resolveSet;

   ///<summary>The adapters supply the scope's <see cref="DisposalRequirements"/> while the container is alive.<br/>
   /// The scope can still need them after the container has been disposed.</summary>
   internal DisposalRequirements? DisposalRequirements { get; init; }

   public object Resolve(Type serviceType) => _resolve(serviceType);
   public IEnumerable<object> ResolveSet(Type serviceType) => _resolveSet(serviceType);
}
