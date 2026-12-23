namespace Compze.DependencyInjection.Abstractions;

///<summary>A service that a container can't supply, found by <see cref="IDependencyInjectionContainer.FindMissingServices"/>.</summary>
public sealed class MissingService
{
   internal MissingService(IReadOnlyList<Type> dependencyPath, bool isComponentSetServiceType)
   {
      DependencyPath = dependencyPath;
      IsComponentSetServiceType = isComponentSetServiceType;
   }

   ///<summary>The type of the service that the container can't supply.</summary>
   public Type ServiceType => DependencyPath[^1];

   ///<summary>How the requested service comes to need <see cref="ServiceType"/>: the service types from the requested one to<br/>
   /// <see cref="ServiceType"/>, where the component supplying each depends on the next. When the requested service itself is<br/>
   /// missing, it is the only one.</summary>
   public IReadOnlyList<Type> DependencyPath { get; }

   ///<summary>Whether <see cref="ServiceType"/> is registered, but as the service type of a component set (<c>ForSet(...)</c>), which<br/>
   /// <see cref="IServiceResolver.Resolve"/> rejects. <see cref="IComponentSet{TService}"/> and <see cref="IServiceResolver.ResolveSet"/><br/>
   /// supply the set.</summary>
   public bool IsComponentSetServiceType { get; }

   ///<summary>One line for an error message: what is wrong with <see cref="ServiceType"/>, and the <see cref="DependencyPath"/> to it.</summary>
   public override string ToString() => DependencyPath.Count == 1 ? Problem : $"{Problem} Needed through: {string.Join(" -> ", DependencyPath)}";

   string Problem => IsComponentSetServiceType
                        ? $"{ServiceType} is registered as a component set member, so no single service can be resolved for it: use IComponentSet<{ServiceType.Name}> to get the whole set."
                        : $"{ServiceType} is not registered.";
}
