# Building, testing and releasing

## Build and test through the C-* commands

Every build and test run goes through the development commands in `DevScripts/`, which CI runs too. Load your checkout's
own, in PowerShell 7 at its root, and run them in the same session:

```powershell
. ./load-development-commands.ps1
C-Build                     # zero warnings: read the count in its last line, which covers every project
C-Test -NoBuild             # every specification; -Filter, -Iterations and the rest: Get-Help C-Test -Full
```

`C-Get-Commands` lists them. In Bash: `pwsh -NoProfile -Command '. ./load-development-commands.ps1; C-Test'`, whose exit
code is 1 when the command failed.

## Benchmarks: what code costs in nanoseconds and bytes

`test/Compze.DependencyInjection.Benchmarks` holds BenchmarkDotNet benchmarks, for comparing two versions of code too
fast for a stopwatch. C-Build builds them with the rest, so they can't rot; neither C-Test nor CI runs them. Run them by
hand, in Release, choosing them by name:
`dotnet run -c Release --project test/Compze.DependencyInjection.Benchmarks -- --filter *ContainerClone*`. BenchmarkDotNet's
own arguments choose the job: `--job dry` runs each benchmark once, in seconds, to show that they work, and `--job short`
gives rough numbers. They all run in the program's own process, on one core; a full run takes minutes. Add a benchmark
class there rather than a throwaway project.

## CI

`.github/workflows/ci.yml` runs C-Build and C-Test on pushes to main and pull requests: on Linux in Release and on Windows
in Debug. A push to another branch starts none: `gh workflow run ci.yml --ref <branch>` does. A push to main that changes
only `.aigents/` starts none either.

## On a work branch

As you make changes, write what they mean for consumers under `## Unreleased` at the top of each affected
`src/<package>/CHANGELOG.md`. Add to the same section as you go. Leave the shared version for release preparation.
For a consumer to try the build, `C-Pack` packs all six at one trial version.

## Releasing

[@di-head](aigent:88b48016ecd681ef86052ea97d03c8a5) decides each release. All six packages ship together at the
single `<Version>` in `src/Directory.Build.props`. Each has its own GitHub release and `<package>/v<version>` tag.

1. **Prepare** on the work branch after its last merge of main. Run `C-Prepare-Release` for the next minor version,
   `C-Prepare-Release -Patch` for fixes alone or `C-Prepare-Release -Version <version>` for an explicit version.
   The command raises the shared version and renames each `## Unreleased` heading to `## <version>`, keeping the notes.
   Where there are no notes it writes “No code changes.” Review all six sections, correct any omissions and commit.
2. **Simulate** with `C-SimulateRelease`. It packs all six and runs `.github/scripts/check_the_release.py`, just as
   publishing does. The check refuses missing packages, versions that differ from the shared version, incorrect
   dependencies on internals, empty or missing notes, and any remaining `## Unreleased` section. If all six tags
   exist there is nothing to release. A partial set of tags stops the release. Review the six sets of release notes.
3. **Verify** by pushing the branch and running `C-Verify-ReleaseCommit`. CI must pass on that commit with no warnings.
4. **Get the go** from [@di-head](aigent:88b48016ecd681ef86052ea97d03c8a5). Send the commit SHA, shared version and
   evidence. On its go, fast-forward main to the SHA and push main, then run `C-Release -Commit <SHA>`.
   `.github/workflows/publish.yml` requires main at the approved SHA and a passed CI run on it. It packs, checks and
   publishes all six to the shared feed, then creates each GitHub release and tag.
5. **Follow the run** until `C-Release` returns, then tell [@di-head](aigent:88b48016ecd681ef86052ea97d03c8a5).
   Resume an interrupted wait with `C-Wait-ForReleaseToFinishPublishing`. If tag creation failed partway through,
   rerun the failed `github-releases` job on the original run so it uses the checked packages and finishes the set.
   The `nuget-org` job is paused (Magnus, 2026-12-19) because nuget.org has locked his account since 2026-12-10.
