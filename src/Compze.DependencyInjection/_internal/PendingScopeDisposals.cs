using System.Runtime.ExceptionServices;
using Compze.SystemBX;
using Compze.Threading.ResourceAccess;
using Compze.Threading.Tasks;

namespace Compze.DependencyInjection._internal;

///<summary>Tracks the asynchronous scope disposals that synchronous runs can't await. The container finishes them<br/>
/// before disposing its own components. Once it stops accepting disposals, failures go to the thread pool instead.</summary>
///<remarks>Each container, including each clone and child, has its own queue. Successful disposals are forgotten<br/>
/// as they complete.</remarks>
sealed class PendingScopeDisposals
{
   readonly IThreadShared<DisposalQueue> _disposals = IThreadShared.New(new DisposalQueue());

   internal void Add(Task disposal)
   {
      if(disposal.IsCompletedSuccessfully) return;
      _ = _disposals.Locked(it => it.TryAdd(disposal))
             ? ForgetAfterSuccessAsync(disposal)
             : RethrowLateFailureOnThreadPoolAsync(disposal);
   }

   ///<summary>Leaves the queue open if the container must retry disposal asynchronously.</summary>
   internal void CloseForSynchronousDisposal() => _disposals.Locked(it => it.CloseIfAllFinished());

   ///<summary>Reports failures after <see cref="CloseForSynchronousDisposal"/> has established that every disposal has finished.</summary>
   internal void ThrowWhatTheyFailedOn()
   {
      var failures = new FailureGatherer();
      foreach(var disposal in _disposals.Locked(it => it.TakeAllOrClose()))
         failures.Run(() => ThrowWhatItFailedOn(disposal));
      failures.ThrowIfAny(SeveralScopeDisposalsFailed);
   }

   ///<summary>Awaits every disposal, a disposal added meanwhile too, then throws what they failed on: one failure as itself, several as<br/>
   /// an <see cref="AggregateException"/>. With none to await, it completes on the calling thread.</summary>
   internal async Task FinishAsync()
   {
      var failures = new FailureGatherer();
      while(_disposals.Locked(it => it.TakeAllOrClose()) is { Count: > 0 } disposals)
         foreach(var disposal in disposals)
            await failures.RunAsync(() => disposal).caf();

      failures.ThrowIfAny(SeveralScopeDisposalsFailed);
   }

   const string SeveralScopeDisposalsFailed = "Several asynchronous disposals of the scopes of synchronous runs failed.";

   async Task ForgetAfterSuccessAsync(Task disposal)
   {
      await disposal.caf(ConfigureAwaitOptions.SuppressThrowing);
      if(disposal.IsCompletedSuccessfully) _disposals.Locked(it => it.Forget(disposal));
   }

   ///<summary>Throw outside any task so the host's unhandled exception policy applies.</summary>
   static async Task RethrowLateFailureOnThreadPoolAsync(Task disposal)
   {
      var failures = new FailureGatherer();
      if(!await failures.RunAsync(() => disposal).caf())
         ThreadPool.UnsafeQueueUserWorkItem(static it => it.ThrowIfAny(SeveralScopeDisposalsFailed), failures, preferLocal: false);
   }

   static void ThrowWhatItFailedOn(Task disposal)
   {
      if(disposal.Exception is {} failure) ExceptionDispatchInfo.Throw(failure.InnerExceptions.Single());
      if(disposal.IsCanceled) throw new TaskCanceledException(disposal);
   }

   sealed class DisposalQueue
   {
      List<Task> _pending = [];
      bool _closed;

      internal bool TryAdd(Task disposal)
      {
         if(_closed) return false;
         _pending.Add(disposal);
         return true;
      }

      internal void Forget(Task disposal) => _pending.Remove(disposal);

      internal void CloseIfAllFinished()
      {
         if(_pending.Any(it => !it.IsCompleted))
            throw new InvalidOperationException($"A synchronous run's scope is still disposing asynchronously. Use {nameof(IAsyncDisposable.DisposeAsync)} on the container. Nothing has been disposed by the container.");

         _closed = true;
      }

      ///<summary>Asynchronous disposal accepts more scopes while it awaits a batch. Finding no more and<br/>
      /// closing must happen under the same lock as <see cref="TryAdd"/>.</summary>
      internal IReadOnlyList<Task> TakeAllOrClose()
      {
         if(_pending.Count == 0)
         {
            _closed = true;
            return [];
         }

         var all = _pending;
         _pending = [];
         return all;
      }
   }
}
