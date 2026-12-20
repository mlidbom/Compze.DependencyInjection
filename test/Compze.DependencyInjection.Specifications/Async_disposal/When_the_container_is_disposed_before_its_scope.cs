using Compze.DependencyInjection.Abstractions;
using Compze.DependencyInjection.Specifications.Infrastructure;
using Compze.Must;
using static Compze.Must.MustActions;

namespace Compze.DependencyInjection.Specifications.Async_disposal;

public class When_the_container_is_disposed_before_its_scope
{
   [DependencyInjectionContainerMatrix]
   public void the_synchronous_runner_can_repeat_the_check_the_work_made_before_disposing_the_container()
   {
      var container = DependencyInjectionContainerFactory.CreateContainerBuilder().Build();
      container.ScopeFactory.ExecuteInIsolatedScope(it =>
      {
         it.RequireSynchronousDisposeMethodOfAllResolvedComponents();
         container.Dispose();
      });
   }

   [DependencyInjectionContainerMatrix]
   public async Task the_asynchronous_runner_finishes_after_the_work_checks_synchronous_disposal_and_disposes_the_container()
   {
      var container = DependencyInjectionContainerFactory.CreateContainerBuilder().Build();
      await container.ScopeFactory.ExecuteInIsolatedScopeAsync(async it =>
      {
         it.RequireSynchronousDisposeMethodOfAllResolvedComponents();
         await container.DisposeAsync();
      });
   }

   [DependencyInjectionContainerMatrix]
   public void the_synchronous_runner_disposes_the_scoped_component_once_when_the_work_returns()
   {
      var builder = DependencyInjectionContainerFactory.CreateContainerBuilder();
      builder.Registrar.Register(Scoped.For<DisposableComponent>().CreatedBy(() => new DisposableComponent()));
      var container = builder.Build();

      var component = container.ScopeFactory.ExecuteInIsolatedScope(it =>
      {
         var scoped = it.Resolve<DisposableComponent>();
         container.Dispose();
         scoped.Disposals.Must().Be(0);
         return scoped;
      });

      component.Disposals.Must().Be(1);
   }

   [DependencyInjectionContainerMatrix]
   public async Task the_asynchronous_runner_awaits_the_scoped_components_disposal_when_the_work_returns()
   {
      var container = AContainerWithAnAsyncOnlyComponent();
      var component = await container.ScopeFactory.ExecuteInIsolatedScopeAsync(async it =>
      {
         var scoped = it.Resolve<AsyncOnly>();
         await container.DisposeAsync();
         scoped.Disposals.Must().Be(0);
         return scoped;
      });

      component.Disposals.Must().Be(1);
   }

   [DependencyInjectionContainerMatrix]
   public async Task the_scope_refuses_synchronous_disposal_and_then_disposes_its_async_only_component_once_asynchronously()
   {
      var container = AContainerWithAnAsyncOnlyComponent();
      var scope = container.ScopeFactory.BeginScope();
      var component = scope.Resolver.Resolve<AsyncOnly>();
      await container.DisposeAsync();

      Invoking(scope.Dispose).Must().Throw<InvalidOperationException>()
         .Which.Message.Must().Contain(nameof(AsyncOnly)).Contain(nameof(IAsyncDisposable.DisposeAsync));
      component.Disposals.Must().Be(0);

      await scope.DisposeAsync();
      component.Disposals.Must().Be(1);
   }

   [DependencyInjectionContainerMatrix]
   public void the_synchronous_runner_still_refuses_a_scope_that_owns_an_async_only_component()
   {
      var container = AContainerWithAnAsyncOnlyComponent();
      Invoking(() => container.ScopeFactory.ExecuteInIsolatedScope(it =>
      {
         it.Resolve<AsyncOnly>();
         container.Dispose();
      })).Must().Throw<InvalidOperationException>()
         .Which.Message.Must().Contain(nameof(AsyncOnly)).Contain(nameof(IAsyncDisposable.DisposeAsync));
   }

   static IDependencyInjectionContainer AContainerWithAnAsyncOnlyComponent()
   {
      var builder = DependencyInjectionContainerFactory.CreateContainerBuilder();
      builder.Registrar.Register(Scoped.For<AsyncOnly>().CreatedBy(() => new AsyncOnly()));
      return builder.Build();
   }

   sealed class DisposableComponent : IDisposable
   {
      internal int Disposals { get; private set; }
      public void Dispose() => Disposals++;
   }

   sealed class AsyncOnly : IAsyncDisposable
   {
      internal int Disposals { get; private set; }

      public async ValueTask DisposeAsync()
      {
         await Task.Yield();
         Disposals++;
      }
   }
}
