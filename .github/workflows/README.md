# GitHub Actions workflows

## Contents

- [Legacy workflows (v1)](#legacy-workflows-v1)
- [SDK-style package check (v2)](#sdk-style-package-check-v2)

## Legacy workflows (v1)

The unversioned `check-package-lock.yml`, `check-packages-updated.yml`, and
`update-dependencies.yml` workflows remain unchanged for legacy
`.nfproj`/`packages.config` consumers.

## SDK-style package check (v2)

`check-packages-updated-v2.yml` checks SDK-style solutions using the same approach
as v1: restore, try upgrading packages in the disposable checkout, then fail if
Git reports changes. Nothing is committed or pushed. There is no v2 scheduled
update workflow or separate v2 lock-check workflow.

```yaml
permissions:
  contents: read

jobs:
  check_packages_updated:
    uses: nanoframework/nf-tools/.github/workflows/check-packages-updated-v2.yml@main
    with:
      solution: MyLibrary.slnx
```

Inputs:

| Input | Default | Description |
| --- | --- | --- |
| `solution_location` | `.` | Working directory within the checkout. |
| `solution` | Empty | `.sln`/`.slnx` path or pattern relative to that directory. Must select exactly one solution; empty selects the only top-level solution. |
| `sdkVersion` | `10.0.x` | .NET SDK installed for restore and package analysis. |
| `prerelease` | `Auto` | dotnet-outdated policy: `Auto`, `Always`, or `Never`. |

The workflow uses published **dotnet-outdated-tool 4.9.0** for upgrades, then
restores again with `--force-evaluate` to refresh lock files. Missing or stale
locks appear as Git changes and fail the check. Restore locking is disabled only
in the disposable checkout so existing `RestoreLockedMode=true` does not prevent
this comparison.

`Auto` follows prereleases for dependencies already using them; `Always` opts
in more broadly and `Never` requests stable versions. The tool's declared-range
and development-dependency rules still apply. `nanoFramework.NET.Sdk` is excluded
so SDK upgrades remain deliberate. There is no legacy VS2022 SourceLink 10.x cap
in this .NET 10 workflow.

NuGet sources and credentials come from the consumer's normal NuGet.Config
hierarchy. A `dotnet list package --outdated` JSON query rejects unresolved
packages before upgrading: dotnet-outdated can otherwise mistake an unavailable
package for an already-current one. Native command failures also fail the job.

The workflow is self-contained and does not change `nanodu`, install legacy
build components, edit nuspecs, or create dependency PRs. Retain the consumer's
build/test checks; this check does not qualify package or runtime compatibility.
Pin the reusable workflow to a reviewed commit for reproducible consumption.
