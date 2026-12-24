using System.ComponentModel;
using System.Runtime.CompilerServices;
using Compze.DependencyInjection._private;
using Compze.DependencyInjection.Abstractions;
using Compze.Threading.Tasks;
using JetBrains.Annotations;

namespace Compze.DependencyInjection;

// ReSharper disable once InconsistentNaming a mixin is named {TypeName}MI after the type it extends; here that type is the interface IScopeFactory
public static class IScopeFactoryMI
{
   const string ExecuteInIsolatedScopeRefusesAsyncWork = $"{nameof(ExecuteInIsolatedScope)} would end the scope before async work has finished. Use {nameof(ExecuteInIsolatedScopeAsync)}, and await it.";

   extension(IScopeFactory @this)
   {
      ///<summary>Runs <paramref name="function"/> in a fresh <see cref="IScope"/> with no transaction of its own — the async<br/>
      /// form of <see cref="ExecuteInIsolatedScope{TResult}(IScopeFactory,Func{IScopeResolver,TResult})"/>:<br/>
      /// an ambient transaction, when the caller has one, flows across the function's awaits and is left as it is.</summary>
      public async Task<TResult> ExecuteInIsolatedScopeAsync<TResult>([InstantHandle]Func<IScopeResolver, Task<TResult>> function)
      {
         var scope = @this.BeginScope();
         await using var _ = scope.caf();
         return await function(scope.Resolver).caf();
      }

      ///<summary>Runs <paramref name="action"/> in a fresh <see cref="IScope"/> with no transaction of its own — see <see cref="ExecuteInIsolatedScopeAsync{TResult}"/>.</summary>
      public async Task ExecuteInIsolatedScopeAsync([InstantHandle]Func<IScopeResolver, Task> action)
      {
         var scope = @this.BeginScope();
         await using var _ = scope.caf();
         await action(scope.Resolver).caf();
      }

      ///<summary>Runs <paramref name="function"/> in a fresh <see cref="IScope"/> with no transaction of its own — the context<br/>
      /// for work that changes nothing, such as executing a tuery. An ambient transaction, when the caller has one, is left as<br/>
      /// it is, so reads join its consistency.</summary>
      ///<remarks>
      /// <para>Async work doesn't compile here: it would still be running when the scope ends. Use <see cref="ExecuteInIsolatedScopeAsync{TResult}"/>.</para>
      /// <para>Use <see cref="ExecuteInIsolatedScopeAsync{TResult}"/> if the scope can own an async-only component. Otherwise<br/>
      /// the runner throws after the work returns. A failure of the work takes precedence. Work that must be refused earlier,<br/>
      /// such as before it commits a transaction of its own, requires that of its scope itself, with<br/>
      /// <see cref="IScopeResolverMI.RequireSynchronousDisposeMethodOfAllResolvedComponents"/>.</para>
      /// <para>When the scope needs asynchronous cleanup, <see cref="IDependencyInjectionContainer"/> normally reports<br/>
      /// any cleanup failure during disposal. If the container has already stopped accepting cleanup, the failure is<br/>
      /// rethrown on the thread pool under the host's unhandled exception policy, which normally ends the process.</para>
      ///</remarks>
      public TResult ExecuteInIsolatedScope<TResult>([InstantHandle]Func<IScopeResolver, TResult> function)
      {
         var scope = @this.BeginScope();
         try
         {
            var result = function(scope.Resolver);
            RequireSynchronousDisposeMethodOfAllResolvedComponents(scope);
            return result;
         }
         finally { EndSynchronousRun(scope); }
      }

      ///<summary>Runs <paramref name="action"/> in a fresh <see cref="IScope"/> with no transaction of its own.<br/>
      /// See <see cref="ExecuteInIsolatedScope{TResult}(IScopeFactory,Func{IScopeResolver,TResult})"/>.</summary>
      public void ExecuteInIsolatedScope([InstantHandle]Action<IScopeResolver> action) =>
         @this.ExecuteInIsolatedScope(action.ToFunc());
   }

   extension(IScopeFactory @this)
   {
      ///<summary>Makes passing async work to <see cref="ExecuteInIsolatedScope(IScopeFactory,Action{IScopeResolver})"/> a compile error.<br/>
      /// Use <see cref="ExecuteInIsolatedScopeAsync(IScopeFactory,Func{IScopeResolver,Task})"/>.</summary>
      ///<remarks>The compiler prefers this overload for any function that it sees returning a <see cref="Task"/>. It is generic, rather than<br/>
      /// taking a function that returns <see cref="Task"/>, because a lambda that always throws converts to that too, and is no async work.<br/>
      /// <paramref name="unused"/> only gives it a signature of its own: constraints are not part of one.</remarks>
      [Obsolete(ExecuteInIsolatedScopeRefusesAsyncWork, error: true), EditorBrowsable(EditorBrowsableState.Never), OverloadResolutionPriority(1)]
      public TTask ExecuteInIsolatedScope<TTask>(Func<IScopeResolver, TTask> function, TTask? unused = null) where TTask : Task =>
         throw new NotSupportedException(ExecuteInIsolatedScopeRefusesAsyncWork);

      ///<summary>Makes passing work that returns a <see cref="ValueTask"/> to <see cref="ExecuteInIsolatedScope(IScopeFactory,Action{IScopeResolver})"/> a compile error.<br/>
      /// Use <see cref="ExecuteInIsolatedScopeAsync(IScopeFactory,Func{IScopeResolver,Task})"/>, with an async lambda that awaits the work.</summary>
      ///<remarks>Only <see cref="ValueTask"/> itself meets the constraint, which names it in the one way that C# allows for a struct.</remarks>
      [Obsolete(ExecuteInIsolatedScopeRefusesAsyncWork, error: true), EditorBrowsable(EditorBrowsableState.Never), OverloadResolutionPriority(1)]
      public TValueTask ExecuteInIsolatedScope<TValueTask>(Func<IScopeResolver, TValueTask> function, TValueTask? unused = null) where TValueTask : struct, IEquatable<ValueTask> =>
         throw new NotSupportedException(ExecuteInIsolatedScopeRefusesAsyncWork);

      ///<summary>Makes passing work that returns a <see cref="ValueTask{TResult}"/> to <see cref="ExecuteInIsolatedScope(IScopeFactory,Action{IScopeResolver})"/> a compile error.<br/>
      /// Use <see cref="ExecuteInIsolatedScopeAsync{TResult}"/>, with an async lambda that awaits the work.</summary>
      [Obsolete(ExecuteInIsolatedScopeRefusesAsyncWork, error: true), EditorBrowsable(EditorBrowsableState.Never)]
      public TResult ExecuteInIsolatedScope<TResult>(Func<IScopeResolver, ValueTask<TResult>> function) =>
         throw new NotSupportedException(ExecuteInIsolatedScopeRefusesAsyncWork);
   }

   static void RequireSynchronousDisposeMethodOfAllResolvedComponents(IScope scope)
   {
      if(scope is IScopeOfASynchronousRun run) run.RequireSynchronousDisposeMethodOfAllResolvedComponents();
      else scope.Resolver.RequireSynchronousDisposeMethodOfAllResolvedComponents();
   }

   static void EndSynchronousRun(IScope scope)
   {
      if(scope is IScopeOfASynchronousRun run) run.EndSynchronousRun();
      else scope.Dispose();
   }
}
