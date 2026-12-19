# What Compze.DependencyInjection is, and how this repository is laid out

Dependency injection over interchangeable containers, Microsoft's and Autofac, with their generic-host integration, of
the Compze family. It lived in Compze's repository and moved here with its history on 2026-12-19, at 0.69.0-alpha, so
that it releases on its own cadence, verified by its own specifications. Compze, Cloyt, Deskmancer and JAStudio consume it
as packages.

> **Pre-1.0:** no compatibility constraints beyond what a release's changelog says. Optimize for the best long-term
> design. Code must still build with zero warnings, and every specification must still pass.

## Packages

Each package has its own version, in its project file, and its own cadence: a release publishes it when its version is
raised, under the tag `<package>/v<version>`.

- **Compze.DependencyInjection:** the container-agnostic abstraction: registration, lifestyles, scopes and disposal.
- **Compze.DependencyInjection.Microsoft** and **.Autofac:** the abstraction over Microsoft.Extensions.DependencyInjection
  and over Autofac. Each uses Compze.DependencyInjection's internals and requires the exact version it was built against,
  so each release of Compze.DependencyInjection releases both.
- **Compze.DependencyInjection.Extensions.Hosting:** what the generic host's integration of a container builds on.
- **Compze.DependencyInjection.Microsoft.Extensions.Hosting** and **.Autofac.Extensions.Hosting:** each container's
  integration with the generic host. Each uses Compze.DependencyInjection.Extensions.Hosting's internals, so each
  release of it releases both.

## Layout

- `src/<package>`: each package, with its README.md (the package's readme on nuget.org) and its CHANGELOG.md.
  `src/Compze.DependencyInjection/dev_docs` holds the design history.
- `test/Compze.DependencyInjection.Specifications`: the specifications. Each runs once for each container, through
  `DependencyInjectionContainerMatrixAttribute`, an xUnitMatrix theory over `DIContainer`.
- `test/Compze.DependencyInjection.MsDiCompliance`: Microsoft's own specification of a container,
  Microsoft.Extensions.DependencyInjection.Specification.Tests, run on both of ours. It runs on xUnit 2, which that
  package is built on.
- `test/Compze.DependencyInjection.Tests.CodePolicies`: the code policies, which judge the compiled assemblies.
- `test/Compze.DependencyInjection.Benchmarks`: BenchmarkDotNet benchmarks, run by hand.
- No FlexRef: projects reference each other as projects, and the other Compze fprojs' packages as packages at a version:
  Compze.Contracts, Compze.Underscore, Compze.Unit and Compze.SystemBX of Compze.Utilities, and Compze.Threading, in the
  libraries; Compze.Must, Compze.xUnitBDD and Compze.xUnitMatrix in the specifications.

## Who owns it

`di-head`, since 2026-12-19: the fproj, its main branch, and every release's go.
