---
name: release-order-with-utilities-and-threading
description: "How a breaking release of Utilities or Compze.Threading reaches DI, and the order DI and Compze release after it (agreed 2026-12-19)"
metadata:
  node_type: memory
  type: project
  originSessionId: 6cfa22d3-110f-4385-b178-05156bb972b4
  modified: 2026-12-19T12:17:51.255Z
---

**Utilities** (utilities-head: Contracts, Underscore, Unit, SystemBX, Must, the xUnit family): a breaking release is
one release, with the old API gone. Its tag waits until Compze, and each of DbPool, Compze.Threading and
Compze.DependencyInjection that uses the family, has prepared its move. DI releases right after the tag, then Compze
if it takes DI. This is utilities-head's rule 010, Magnus 2026-12-19.

**Compze.Threading** (threading-head): it tells DI before a breaking release, waits for DI's move, and tells DI when
the shared feed serves a release. Threading doesn't use DI.

**Why:** NuGet's 0.x ranges let a consumer mix packages built on the old and new API, and that fails at run time.

**How to apply:** when either head warns of a breaking release, prepare DI's move on a branch, tell them when it's
ready, and release DI right after their tag. Then tell compze-head, per
[[what-di-s-consumers-need-before-a-release]].
