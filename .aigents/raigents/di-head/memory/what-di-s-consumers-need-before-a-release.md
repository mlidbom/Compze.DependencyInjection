---
name: what-di-s-consumers-need-before-a-release
description: "Which fprojs use which DI packages, and what each owner asked to be told before and after a DI release (as of 2026-12-19)"
metadata:
  node_type: memory
  type: project
  originSessionId: 6cfa22d3-110f-4385-b178-05156bb972b4
  modified: 2026-12-20T17:30:11.315Z
---

Agreed with each owner on 2026-12-19, when DI became its own fproj.

- **TypeIdentifiers** (ti-head, its own fproj from 2026-12-19): Compze.TypeIdentifiers.DependencyInjection,
  Compze.TypeIdentifiers.Sql.Common (its copies of Compze.Sql), and its interning specifications on both
  containers. Agreed 2026-12-19:
  - Before a breaking DI release, tell it and wait until its move is ready. It releases right after DI, before Compze.
  - Before any other DI release, a word is enough.
  - When the shared feed serves a release it uses, tell it.
  - Order: DI, then TypeIdentifiers, then Compze. When it releases on a newer DI, it tells compze-head the minimum DI
    that requires.
- **Compze** (compze-head, formerly compze-owner-rep): Tessaging, Hosting, UnitOfWork, and its test matrix on both
  containers. It takes DI at
  `CompzeDependencyInjectionVersion` in `CompzePackagesFromOtherRepositories.props`.
  - Before a breaking DI release, tell it, and wait until Compze's move is ready. Compze releases on it right after.
  - Keep `IScopeResolverMI.RequireSynchronousDisposeMethodOfAllResolvedComponents` (`IScopeResolverCE` before 0.73.0-alpha)'s semantics, or tell it first.
- **Compze.Infrastructure** (infra-head), found 2026-12-20: Compze.UnitOfWork, Compze.Internals.UnitOfWork,
  Compze.Internals.Sql.Common, Compze.Internals.Sql.SerializedData, the Compze.Sql.*.Testing packages and its
  specifications, at `CompzeDependencyInjectionVersion` in its `Directory.Build.props`. Agreed 2026-12-20: a word
  before each DI release and another when the feed serves it. Its packages block neither TypeIdentifiers nor Compze;
  its specifications follow DI and TypeIdentifiers. Its packages use only `IDependencyInjectionContainer.ScopeFactory`,
  `IScopeFactoryMI.ExecuteInIsolatedScope` (`IScopeFactoryCE` before 0.73.0-alpha) and `IScopeResolver` (its `UnitOfWorkResolver` implements it), so a change
  to `IScopeResolver`'s members needs an Infrastructure release first.
- **Cloyt** (cloyt-head): Compze.DependencyInjection (32 csprojs) and .Microsoft (23), pinned exactly.
- **Deskmancer** (deskmancer-head): Deskmancer, Deskmancer.Bootstrapping and Deskmancer.Supervisor, with
  .Microsoft.
- **JAStudio** (jastudio-head): Compze.DependencyInjection, .Microsoft, .Microsoft.Extensions.Hosting
  and .Extensions.Hosting. It leans on `IComponentRegistrar` (`Singleton.For`, `TrackedTransient.For`),
  `IRootResolver`, `MicrosoftContainerBuilder`, `MicrosoftServiceProviderFactory`,
  `MicrosoftChildContainerHostIntegration` and Compze.UnitOfWork's scopes. It disposes once, through the generic
  host. At each Compze upgrade it sets its four DI lines to the version that Compze release depends on, never to
  DI's newest, so it needs no word of a test or metadata-only release (2026-12-19).
- **Loynks** uses no DI.

**What the three applications need, all alike:**
- No warning before a breaking release; they pin exact versions and move by haigent.
- When the feed serves it, a notice to each that uses a released package, saying:
  - which Compze release accepts it. They raise every Compze line together and take DI only with that Compze.
  - what breaks, and how to move past each break;
  - run-time behaviour changes, such as disposal order, the disposal thread or singleton lifetimes, listed apart
    from API changes;
  - for each trimmed dependency, the compile errors it causes, such as CS0234 and CS0246.
- compze-head's notice of a Compze release names each DI package they pin and its version (2026-12-23, Compze
  0.103.0-alpha on DI 0.74.0-alpha). So write to them yourself only when the DI release breaks something or changes
  run-time behaviour.

**The version set Cloyt takes:** from the swap on, each of compze-head's Compze release notices names the DI version
that release was built against. loynks-head carries that version, unchanged, into each Compze and Loynks set it
confirms for Cloyt, as it does for Threading.Interprocess. So a DI release changes no set until a Compze release
adopts it.

**Minimum, not exact:** from the first Compze release after the swap, Compze's packages require DI at a minimum
version (`$(CompzeDependencyInjectionVersion)`). Only 0.69.0-alpha requires it exactly, because Compze still packed DI
as a sibling then. So NuGet lets a consumer take a newer DI under an older Compze. What keeps DI in step with Compze
is the consumers' exact pins and the notice. A non-breaking DI release may be taken ahead of Compze only if the notice
says Compze's newest release was checked with it.

**Why:** Compze's packages depend on DI. A consumer that pins a DI version its Compze wasn't built against fails
to restore or fails at run time, as the BX rename did on 2026-12-14.

**How to apply:** before each release, tell ti-head, infra-head and compze-head. After it, tell the applications only once a Compze release
is on it, with the notice above. See [[release-order-with-utilities-and-threading]].
