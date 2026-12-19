# Compze.DependencyInjection

Dependency injection over interchangeable containers, Microsoft's and Autofac, with their generic-host integration, from
the [Compze](https://github.com/mlidbom/Compze) family: one fluent registration API on either container, lifestyle
validation, scoped resolution, and running work in a scope of its own.

| Package | What it is |
|---|---|
| Compze.DependencyInjection | The container-agnostic abstraction: registration, lifestyles, scopes and disposal. |
| Compze.DependencyInjection.Microsoft | The abstraction over Microsoft.Extensions.DependencyInjection. Uses Compze.DependencyInjection internals and requires the exact version it was built against. |
| Compze.DependencyInjection.Autofac | The abstraction over Autofac. Uses Compze.DependencyInjection internals and requires the exact version it was built against. |
| Compze.DependencyInjection.Extensions.Hosting | What the generic host's integration of a container builds on. |
| Compze.DependencyInjection.Microsoft.Extensions.Hosting | The Microsoft container's integration with the generic host. Uses Compze.DependencyInjection.Extensions.Hosting internals. |
| Compze.DependencyInjection.Autofac.Extensions.Hosting | The Autofac container's integration with the generic host. Uses Compze.DependencyInjection.Extensions.Hosting internals. |

Each package's own README.md, in `src/<package>`, says how to use it, and its CHANGELOG.md what changed in each version.

## Releases

Each package has its own version, in its project file, and each release of it its own tag, `<package>/v<version>`, such
as `Compze.DependencyInjection/v0.69.0-alpha`. Each release of a package releases the packages that use its internals
too, since they require the exact version they were built against. Their releases up to 0.69.0-alpha, in December 2026,
were made from Compze.

## Building

The development commands, the C-* commands, build and test the repository, as CI does. In PowerShell 7, at the root of a
checkout:

```powershell
. ./load-development-commands.ps1   # imports this checkout's C-* commands
C-Build                             # builds, and counts the warnings in every project
C-Test                              # builds, runs every specification, and names each that failed
C-Get-Commands                      # lists the commands; Get-Help <command> -Full says all of each
```

They are in `DevScripts/`. The .NET SDK that `global.json` names is required.

## License

Apache-2.0: see LICENSE.txt.
