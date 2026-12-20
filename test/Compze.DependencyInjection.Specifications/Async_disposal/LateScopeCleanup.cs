using System.Diagnostics;
using System.Runtime.ExceptionServices;
using Compze.DependencyInjection.Abstractions;
using Compze.DependencyInjection.Specifications.Infrastructure;
using Compze.Must;
using static Compze.Must.MustActions;

namespace Compze.DependencyInjection.Specifications.Async_disposal;

///<summary><see cref="ExceptionHandling.SetUnhandledExceptionHandler"/> sets a process-wide handler just once.<br/>
/// Run this scenario in a fresh copy of the specification executable so no other fact can see or change that handler.</summary>
static class LateScopeCleanup
{
   internal enum When { AfterContainerDisposal, DuringSingletonDisposal }

   internal static async Task RunInSeparateProcessAsync(When when)
   {
      var container = DependencyInjectionContainerFactory.CurrentDIContainer;
      var start = new ProcessStartInfo("dotnet")
      {
         ArgumentList = { typeof(LateScopeCleanup).Assembly.Location, nameof(LateScopeCleanup), container.ToString(), when.ToString() },
         CreateNoWindow = true,
         UseShellExecute = false,
         RedirectStandardError = true
      };
      using var child = Process.Start(start)!;
      var errors = await child.StandardError.ReadToEndAsync();
      await child.WaitForExitAsync();
      if(child.ExitCode != 0) throw new InvalidOperationException($"Late cleanup on {container} exited with {child.ExitCode}. {errors}");
   }

   internal static async Task<int> RunAsync(DIContainer containerType, When when)
   {
      var failure = new ApplicationException("The scope failed to dispose after the container closed.");
      var observedOnThreadPool = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
      ExceptionHandling.SetUnhandledExceptionHandler(exception =>
      {
         if(!ReferenceEquals(exception, failure)) return false;
         observedOnThreadPool.SetResult(Thread.CurrentThread.IsThreadPoolThread);
         return true;
      });

      var builder = DependencyInjectionContainerFactory.CreateContainerBuilder(containerType);
      if(when == When.DuringSingletonDisposal) await FailWhileDisposingSingletonAsync(builder, failure);
      else FailAfterContainerDisposal(builder, failure);

      try { (await observedOnThreadPool.Task.WaitAsync(TimeSpan.FromSeconds(15))).Must().BeTrue(); }
      catch(TimeoutException)
      {
         await Console.Error.WriteLineAsync("The host never received the scope's cleanup failure.");
         return 1;
      }

      failure.StackTrace.Must().NotBeNull().Actual.Must().Contain(nameof(AsyncOnly));
      return 0;
   }

   static void FailAfterContainerDisposal(IContainerBuilder builder, Exception failure)
   {
      var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
      builder.Registrar.Register(Scoped.For<AsyncOnly>().CreatedBy(() => new AsyncOnly(release.Task, failure)));
      var container = builder.Build();
      Invoking(() => container.ScopeFactory.ExecuteInIsolatedScope(it =>
      {
         it.Resolve<AsyncOnly>();
         container.Dispose();
      })).Must().Throw<InvalidOperationException>().Which.Message.Must().Contain(nameof(AsyncOnly));

      release.SetResult();
   }

   static async Task FailWhileDisposingSingletonAsync(IContainerBuilder builder, Exception failure)
   {
      builder.Registrar.Register(Scoped.For<AsyncOnly>().CreatedBy(() => new AsyncOnly(Task.CompletedTask, failure)),
                                 Singleton.For<BlockingSingleton>().CreatedBy(() => new BlockingSingleton()));
      var container = builder.Build();
      var singleton = container.RootResolver.Resolve<BlockingSingleton>();
      Task? disposing = null;
      Invoking(() => container.ScopeFactory.ExecuteInIsolatedScope(it =>
      {
         it.Resolve<AsyncOnly>();
         disposing = container.DisposeAsync().AsTask();
         singleton.DisposalStarted.Must().BeTrue();
      })).Must().Throw<InvalidOperationException>().Which.Message.Must().Contain(nameof(AsyncOnly));

      singleton.FinishDisposal();
      await disposing!;
   }

   sealed class BlockingSingleton : IAsyncDisposable
   {
      readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
      internal bool DisposalStarted { get; private set; }
      internal void FinishDisposal() => _release.SetResult();

      public ValueTask DisposeAsync()
      {
         DisposalStarted = true;
         return new ValueTask(_release.Task);
      }
   }

   sealed class AsyncOnly(Task release, Exception failure) : IAsyncDisposable
   {
      readonly Task _release = release;
      readonly Exception _failure = failure;

      public async ValueTask DisposeAsync()
      {
         await _release;
         throw _failure;
      }
   }
}
