using Compze.DependencyInjection.Specifications.Async_disposal;
using Compze.DependencyInjection.Specifications.Infrastructure;
using Xunit.Runner.InProc.SystemConsole;

namespace Compze.DependencyInjection.Specifications;

static class Program
{
   static Task<int> Main(string[] args) =>
      args is [nameof(LateScopeCleanup), var container, var when]
         ? LateScopeCleanup.RunAsync(Enum.Parse<DIContainer>(container), Enum.Parse<LateScopeCleanup.When>(when))
         : ConsoleRunner.Run(args);
}
