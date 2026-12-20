# Compze.DependencyInjection.Autofac

[Autofac](https://www.nuget.org/packages/Autofac) integration for the [Compze](https://github.com/mlidbom/Compze) framework.

## What's in this package?

This package provides an Autofac adapter for Compze's dependency injection abstractions:

- **Container adapter** — `AutofacContainerBuilder`, which builds an `IDependencyInjectionContainer` on Autofac
- **Lifestyle mapping** — Automatic translation between Compze and Autofac service lifetimes
- **Pluggable DI** — Use Autofac as the backing implementation for Compze applications

## Installation

```shell
dotnet add package Compze.DependencyInjection.Autofac
```

## Related packages

| Package | Description |
|---------|-------------|
| [Compze.DependencyInjection](https://www.nuget.org/packages/Compze.DependencyInjection) | The container-agnostic DI abstractions |
| [Compze.DependencyInjection.Autofac.Extensions.Hosting](https://www.nuget.org/packages/Compze.DependencyInjection.Autofac.Extensions.Hosting) | Generic host integration |
| [Compze.DependencyInjection.Microsoft](https://www.nuget.org/packages/Compze.DependencyInjection.Microsoft) | Microsoft DI integration |

## License

Apache-2.0
