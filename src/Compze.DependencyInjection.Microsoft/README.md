# Compze.DependencyInjection.Microsoft

[Microsoft.Extensions.DependencyInjection](https://www.nuget.org/packages/Microsoft.Extensions.DependencyInjection) integration for the [Compze](https://github.com/mlidbom/Compze) framework.

## What's in this package?

This package provides a Microsoft DI adapter for Compze's dependency injection abstractions:

- **Container adapter** — `MicrosoftContainerBuilder`, which builds an `IDependencyInjectionContainer` on Microsoft DI
- **Lifestyle mapping** — Automatic translation between Compze and Microsoft DI service lifetimes
- **Pluggable DI** — Use Microsoft's DI container as the backing implementation for Compze applications

## Installation

```shell
dotnet add package Compze.DependencyInjection.Microsoft
```

## Related packages

| Package | Description |
|---------|-------------|
| [Compze.DependencyInjection](https://www.nuget.org/packages/Compze.DependencyInjection) | The container-agnostic DI abstractions |
| [Compze.DependencyInjection.Microsoft.Extensions.Hosting](https://www.nuget.org/packages/Compze.DependencyInjection.Microsoft.Extensions.Hosting) | Generic host integration |
| [Compze.DependencyInjection.Autofac](https://www.nuget.org/packages/Compze.DependencyInjection.Autofac) | Autofac integration |

## License

Apache-2.0
