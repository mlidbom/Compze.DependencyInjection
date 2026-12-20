using Compze.DependencyInjection.Abstractions;
using Compze.DependencyInjection.Specifications.Infrastructure;
using Compze.Must;
using static Compze.Must.MustActions;

namespace Compze.DependencyInjection.Specifications.Async_disposal;

public class When_a_synchronous_runs_scope_needs_asynchronous_disposal
{
   readonly TaskCompletionSource _firstDisposal = new(TaskCreationOptions.RunContinuationsAsynchronously);
   readonly ApplicationException _secondFailure = new("The second scope failed to dispose.");

   [DependencyInjectionContainerMatrix]
   public async Task the_container_reports_a_failure_added_while_it_awaits_an_earlier_cleanup()
   {
      var container = ContainerAwaitingItsFirstCleanup();
      Task? finishing = null;
      Invoking(() => container.ScopeFactory.ExecuteInIsolatedScope(it =>
      {
         it.Resolve<Failing>();
         finishing = container.DisposeAsync().AsTask();
         finishing.IsCompleted.Must().BeFalse();
      })).Must().Throw<InvalidOperationException>().Which.Message.Must().Contain(nameof(Failing));

      _firstDisposal.SetResult();
      (await InvokingAsync(() => finishing!).Must().ThrowAsync<ApplicationException>()).Which.Must().Be(_secondFailure);
   }

   [DependencyInjectionContainerMatrix]
   public async Task a_refused_synchronous_container_disposal_still_accepts_later_cleanups()
   {
      var container = ContainerAwaitingItsFirstCleanup();
      Invoking(container.Dispose).Must().Throw<InvalidOperationException>().Which.Message.Must().Contain(nameof(IAsyncDisposable.DisposeAsync));
      Invoking(() => container.ScopeFactory.ExecuteInIsolatedScope(it => it.Resolve<Failing>())).Must().Throw<InvalidOperationException>()
         .Which.Message.Must().Contain(nameof(Failing));

      _firstDisposal.SetResult();
      (await InvokingAsync(() => container.DisposeAsync().AsTask()).Must().ThrowAsync<ApplicationException>()).Which.Must().Be(_secondFailure);
   }

   [DependencyInjectionContainerMatrix]
   public async Task after_the_container_has_closed_the_caller_gets_the_refusal_and_the_thread_pool_gets_the_cleanup_failure() =>
      await LateScopeCleanup.RunInSeparateProcessAsync(LateScopeCleanup.When.AfterContainerDisposal);

   [DependencyInjectionContainerMatrix]
   public async Task once_the_container_is_disposing_its_singletons_the_thread_pool_gets_the_cleanup_failure() =>
      await LateScopeCleanup.RunInSeparateProcessAsync(LateScopeCleanup.When.DuringSingletonDisposal);

   IDependencyInjectionContainer ContainerAwaitingItsFirstCleanup()
   {
      var builder = DependencyInjectionContainerFactory.CreateContainerBuilder();
      builder.Registrar.Register(Scoped.For<Waiting>().CreatedBy(() => new Waiting(_firstDisposal.Task)),
                                 Scoped.For<Failing>().CreatedBy(() => new Failing(_secondFailure)));
      var container = builder.Build();
      Invoking(() => container.ScopeFactory.ExecuteInIsolatedScope(it => it.Resolve<Waiting>())).Must().Throw<InvalidOperationException>()
         .Which.Message.Must().Contain(nameof(Waiting));
      return container;
   }

   sealed class Waiting(Task disposal) : IAsyncDisposable
   {
      readonly Task _disposal = disposal;
      public ValueTask DisposeAsync() => new(_disposal);
   }

   sealed class Failing(Exception failure) : IAsyncDisposable
   {
      readonly Exception _failure = failure;
      public ValueTask DisposeAsync() => throw _failure;
   }
}
