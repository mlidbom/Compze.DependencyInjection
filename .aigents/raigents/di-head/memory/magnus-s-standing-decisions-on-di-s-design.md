---
name: magnus-s-standing-decisions-on-di-s-design
description: "What Magnus has decided about DI's design, with the topic of each decision: shutdown, synchronous Dispose, the unit of work, internals grants"
metadata:
  node_type: memory
  type: project
  originSessionId: b2643147-a40c-4ff3-86ec-2168f1f28e1e
  modified: 2026-12-24T12:36:53.150Z
---

Decided before DI became its own fproj on 2026-12-19, and still in force.

- **The container doesn't own the application's shutdown** (2026-12-19,
  [DI blocker: the container's stops before disposal](cloyt:topic?id=ff7b90e7c633451baa39cc6ca7bcbacd)). Magnus: "An
  application is responsible for its own shutdown. The DI container is responsible only for disposing resources, not
  shutdown." A component that needs a stop throws if it is disposed unstopped. He declined JAStudio's wish for more on
  [Compze wish: the generic host stops the tessaging engine](cloyt:topic?id=78df29fd93974415a58b15f70de895dd).
- **Synchronous Dispose refuses asynchronous-only teardown** (2026-11-14,
  [Synchronous Dispose that waits for asynchronous teardown: do the 2026-11-14 decision now](cloyt:topic?id=8b02c60da62a484099be31acc26b5128)).
  - A container's or scope's `Dispose` refuses, before disposing anything, while it owns a component that implements
    only `IAsyncDisposable`. `DisposeAsync` is unaffected.
  - Sealed scopes refuse async-only factory results.
  - The root container owns pending async disposals, refuses a synchronous `Dispose` while any is pending, and surfaces
    their failures at its next disposal.
- **The unit of work isn't DI** ([The unit of work out of DI](cloyt:topic?id=b2318e96139e4f3697d294b098327942)). Its
  runners rely on one member of DI's, named in [[what-di-s-consumers-need-before-a-release]].
- **`ResolvingFromTheRoot` was deleted, not made public**
  ([DI blocker: ResolvingFromTheRoot is internal](cloyt:topic?id=96be23b87e9446a990bd3c68daf8e138)).
- **DI has a repository of its own,** rather than a release family in Compze.Utilities
  ([DI blocker: where DI goes](cloyt:topic?id=722e999019d54eb2a682b7298b19924b), 2026-12-19).
- **No `InternalsVisibleTo` grant crosses repositories:** a package that uses another's internals requires its exact
  version, so every DI release would force a release of the other fproj. This one is from compze-head's handover, not
  a quoted decision of Magnus's.

**Why:** consumers ask for these again, and each has an answer already.

**How to apply:** when a request goes against one of these, name the decision and its topic. Only Magnus reopens it.
