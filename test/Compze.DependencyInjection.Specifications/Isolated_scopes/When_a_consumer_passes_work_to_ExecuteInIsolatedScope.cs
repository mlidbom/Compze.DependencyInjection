using Compze.DependencyInjection.Specifications.Infrastructure;
using Compze.Must;
using Compze.xUnitBDD;
using Xunit;

namespace Compze.DependencyInjection.Specifications.Isolated_scopes;

public class When_a_consumer_passes_work_to_ExecuteInIsolatedScope
{
   static readonly LibraryConsumer Consumer = new("""
                                                  using System;
                                                  using System.Threading.Tasks;
                                                  using Compze.DependencyInjection;
                                                  using Compze.DependencyInjection.Abstractions;

                                                  interface IUserReader
                                                  {
                                                     int Count();
                                                     Task RefreshAsync();
                                                     Task<int> CountAsync();
                                                     ValueTask RefreshValueTaskAsync();
                                                     ValueTask<int> CountValueTaskAsync();
                                                  }
                                                  """);

   [Theory]
   [InlineData("async scope => await scope.Resolve<IUserReader>().RefreshAsync()")]
   [InlineData("async scope => await scope.Resolve<IUserReader>().CountAsync()")]
   [InlineData("async scope => { await Task.Yield(); return 42; }")]
   [InlineData("async scope => { await Task.Yield(); throw new Exception(); }")]
   [InlineData("scope => scope.Resolve<IUserReader>().RefreshAsync()")]
   [InlineData("scope => scope.Resolve<IUserReader>().CountAsync()")]
   [InlineData("scope => scope.Resolve<IUserReader>().RefreshValueTaskAsync()")]
   [InlineData("scope => scope.Resolve<IUserReader>().CountValueTaskAsync()")]
   [InlineData("functionReturningATask")]
   public void async_work_is_an_error_that_names_ExecuteInIsolatedScopeAsync(string work) =>
      WarningsAndErrorsOf(work).Single().Must().StartWith("Error CS0619").Contain("Use ExecuteInIsolatedScopeAsync");

   [Theory]
   [InlineData("scope => {}")]
   [InlineData("scope => { scope.Resolve<IUserReader>().Count(); }")]
   [InlineData("scope => scope.Resolve<IUserReader>().Count()")]
   [InlineData("scope => scope.Resolve<IUserReader>()")]
   [InlineData("scope => (string?)null")]
   [InlineData("scope => { throw new Exception(); }")]
   [InlineData("scope => throw new Exception()")]
   [InlineData("functionReturningAnInt")]
   public void synchronous_work_compiles_without_warnings(string work) =>
      WarningsAndErrorsOf(work).Must().BeEmpty();

   [XF] public void work_whose_result_is_of_a_type_parameter_compiles_without_warnings() =>
      Consumer.Compile("static TResult Execute<TResult>(IScopeFactory scopeFactory, Func<IScopeResolver, TResult> work) => scopeFactory.ExecuteInIsolatedScope(work);")
              .WarningsAndErrors.Must().BeEmpty();

   static IReadOnlyList<string> WarningsAndErrorsOf(string work) =>
      Consumer.Compile($$"""
                         static void Execute(IScopeFactory scopeFactory, Func<IScopeResolver, Task> functionReturningATask, Func<IScopeResolver, int> functionReturningAnInt) =>
                            scopeFactory.ExecuteInIsolatedScope({{work}});
                         """).WarningsAndErrors;
}
