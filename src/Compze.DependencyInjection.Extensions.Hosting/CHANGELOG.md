# Changelog

All notable changes to Compze.DependencyInjection.Extensions.Hosting will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/).

## 0.76.0-alpha

- No code changes. Built on Compze.DependencyInjection 0.76.0-alpha, where passing async work to
  `IScopeFactoryMI.ExecuteInIsolatedScope` is a compile error: see its
  [changelog](https://github.com/mlidbom/Compze.DependencyInjection/blob/main/src/Compze.DependencyInjection/CHANGELOG.md).

## 0.75.0-alpha

- No code changes. Built on Compze.DependencyInjection 0.75.0-alpha, whose assertion exceptions change type: see its
  changelog.

## 0.74.0-alpha

- No code changes.

## 0.73.0-alpha

- No code changes. Built on Compze.DependencyInjection 0.73.0-alpha, which renames four extension classes and
  requires Compze.Threading 0.32.0: see its changelog.

## 0.72.0-alpha

- No code changes.

## 0.71.0-alpha

- **No code changes:** built against Compze.DependencyInjection 0.71.0-alpha, in which a container no longer resolves
  components or begins scopes itself. See its changelog for what consumers change.

## 0.70.0-alpha

- **No code changes:** released with DI's other packages, which share one version from this release on.

## 0.69.2-alpha

- **No code changes: released so that all six of DI's packages share one version,** for consumers that pin them
  together. It is built against Compze.DependencyInjection 0.69.2-alpha, whose isolated scopes can finish after their
  container is disposed.

## 0.69.1-alpha

- **No code changes: the first release from DI's own repository,**
  [mlidbom/Compze.DependencyInjection](https://github.com/mlidbom/Compze.DependencyInjection). The package's links and
  its source link point there; those of 0.69.0-alpha point to Compze's repository.
- **Requires Compze.DependencyInjection at a minimum version, 0.69.1-alpha, no longer at exactly the version it was
  built with.** It uses none of Compze.DependencyInjection's internals, so a newer Compze.DependencyInjection serves it
  too.

## 0.69.0-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.68.1-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.68.0-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.67.0-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.66.0-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.65.0-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.64.0-alpha

- **Every Compze package now releases at one version, and requires the Compze packages it depends on at exactly that
  version:** each release publishes all of them. Upgrade them together, all to one version: NuGet refuses a mix of
  versions.

## 0.6.0-alpha

- **Depends on Compze.DependencyInjection,** for the service provider that Compze.DependencyInjection.Microsoft.Extensions.Hosting's and Compze.DependencyInjection.Autofac.Extensions.Hosting's factories hand a host, which disposes the container. Nothing else a consumer of this package sees changed.

## 0.5.0-alpha

- **Targets .NET 11 (`net11.0`) instead of .NET 10, and is compiled with runtime async:** the runtime, instead of state machines the compiler generates, suspends and resumes its async methods, so live stack traces show the real call chain. An application that uses this version must target .NET 11.
- No longer references Microsoft.Extensions.Hosting.Abstractions, which .NET 11's shared framework includes.

## 0.4.0-alpha

- Version bumped in lockstep with the Compze.DependencyInjection package family (0.4.0-alpha). No functional changes.

## 0.3.0-alpha

- Initial pre-release
