using Compze.DependencyInjection._internal;
using Compze.DependencyInjection.Abstractions;

namespace Compze.DependencyInjection._private;

///<summary>A container's <see cref="IDependencyInjectionContainer.RootResolver"/>: resolves from the container's root, through<br/>
/// the <see cref="ServiceResolver"/> that keeps singular services and component sets apart.</summary>
sealed class RootResolver(ServiceResolver resolver) : IRootResolver
{
   readonly ServiceResolver _resolver = resolver;

   public object Resolve(Type serviceType) => _resolver.Resolve(serviceType);

   public IEnumerable<object> ResolveSet(Type serviceType) => _resolver.ResolveSet(serviceType);
}
