using Compze.DependencyInjection.Abstractions;

namespace Compze.DependencyInjection._private;

///<summary>A container's <see cref="IDependencyInjectionContainer.ScopeFactory"/>: begins its scopes through the container adapter.</summary>
sealed class ScopeFactory(Func<IScope> beginScope) : IScopeFactory
{
   readonly Func<IScope> _beginScope = beginScope;

   public IScope BeginScope() => _beginScope();
}
