using Compze.DependencyInjection._private.SystemBX.LinqBX;
using Compze.DependencyInjection.Abstractions;

namespace Compze.DependencyInjection._private;

///<summary>One search for what a container is missing for resolving one service, as<br/>
/// <see cref="IDependencyInjectionContainer.FindMissingServices"/> describes. It reads the registrations, and creates no component.</summary>
///<remarks>It searches breadth first, so that it finds a shortest path to each missing service, and visits each service type once, so<br/>
/// that it ends when components depend on each other.</remarks>
sealed class MissingServiceSearch
{
   readonly RegisteredComponents _registeredComponents;
   readonly Func<Type, bool> _isRegisteredInUnderlyingContainer;

   readonly Queue<IReadOnlyList<Type>> _pathsToVisit = new();
   readonly HashSet<Type> _foundServiceTypes = [];
   readonly List<MissingService> _missingServices = [];

   internal MissingServiceSearch(RegisteredComponents registeredComponents, Func<Type, bool> isRegisteredInUnderlyingContainer)
   {
      _registeredComponents = registeredComponents;
      _isRegisteredInUnderlyingContainer = isRegisteredInUnderlyingContainer;
   }

   internal IReadOnlyCollection<MissingService> Run(Type serviceType)
   {
      EnqueueUnlessFound(serviceType, pathToDependent: []);
      while(_pathsToVisit.TryDequeue(out var path)) Visit(path);
      return _missingServices;
   }

   void EnqueueUnlessFound(Type serviceType, IReadOnlyList<Type> pathToDependent)
   {
      if(_foundServiceTypes.Add(serviceType)) _pathsToVisit.Enqueue([..pathToDependent, serviceType]);
   }

   void Visit(IReadOnlyList<Type> path)
   {
      var serviceType = path[^1];
      if(_registeredComponents.IsAComponentSetServiceType(serviceType))
         _missingServices.Add(new MissingService(path, isComponentSetServiceType: true));
      else if(_registeredComponents.ProvidersOf(serviceType) is [var singularRegistration])
         singularRegistration.TypesResolvedOnCreation.ForEach(it => EnqueueUnlessFound(it, pathToDependent: path));
      else if(!_isRegisteredInUnderlyingContainer(serviceType))
         _missingServices.Add(new MissingService(path, isComponentSetServiceType: false));
   }
}
