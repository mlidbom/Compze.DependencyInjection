namespace Compze.DependencyInjection._private;

interface IScopeOfASynchronousRun
{
   void RequireSynchronousDisposeMethodOfAllResolvedComponents();
   void EndSynchronousRun();
}
