# GitHub Actions workflows

## Contents

- [Legacy workflows (v1)](#legacy-workflows-v1)
- [SDK-style package check (v2)](#sdk-style-package-check-v2)
- [SDK-style lock file check (v2)](#sdk-style-lock-file-check-v2)
- [SDK-style dependency update (v2)](#sdk-style-dependency-update-v2)

## Legacy workflows (v1)

The unversioned `check-package-lock.yml`, `check-packages-updated.yml`, and
`update-dependencies.yml` workflows remain unchanged for legacy
`.nfproj`/`packages.config` consumers.

## SDK-style package check (v2)

`check-packages-updated-v2.yml` checks SDK-style solutions using the same approach
as v1: restore, try upgrading packages in the disposable checkout, then fail if
Git reports changes. Nothing is committed or pushed.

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
| `prerelease` | `Auto` | `Auto`, `Always`, or `Never`. |

The workflow upgrades with [nanodu 2.x](../../tools/DependencyUpdater), the tool
that also opens the update pull requests, so both agree on what is up to date. It
then restores with `--force-evaluate` to refresh lock files. Missing or stale
locks appear as Git changes and fail the check. Restore locking is disabled only
in the disposable checkout so existing `RestoreLockedMode=true` does not prevent
this comparison.

`Auto` follows prereleases for dependencies already using them, `Always` opts in
more broadly and `Never` requests stable versions. The full rules, and the project
layouts that are not supported, are in the
[nanodu README](../../tools/DependencyUpdater/README.md).

NuGet sources and credentials come from the consumer's normal NuGet.Config
hierarchy. A package that no source has fails the job.

The workflow does not install legacy build components or create dependency PRs.
Retain the consumer's build/test checks; this check does not qualify package or
runtime compatibility. Pin the reusable workflow to a reviewed commit for
reproducible consumption.

## SDK-style lock file check (v2)

`check-package-lock-v2.yml` fails if a project in the solution has no
`packages.lock.json`, and lists the ones that don't. Shared projects (`.shproj`)
are skipped. The check has the same name as in v1, `package.lock exists`, so
branch protection rules don't have to change.

```yaml
permissions:
  contents: read

jobs:
  check_package_lock:
    uses: nanoframework/nf-tools/.github/workflows/check-package-lock-v2.yml@main
    with:
      solution: MyLibrary.slnx
```

It takes the `solution_location`, `solution` and `sdkVersion` inputs of the package
check. Submodules are not checked out, so a solution that includes projects from a
submodule fails.

## SDK-style dependency update (v2)

`update-dependencies-v2.yml` updates the packages and lock files of SDK-style
solutions with [nanodu 2.x](../../tools/DependencyUpdater) and opens a pull
request. It takes the same inputs as `update-dependencies.yml`.

```yaml
jobs:
  call-update-dependencies:
    uses: nanoframework/nf-tools/.github/workflows/update-dependencies-v2.yml@main
    secrets: inherit
    with:
      solutionsToCheck: MyLibrary.slnx
      branchToPr: develop
```

Scheduled and `repository_dispatch` runs use the caller file on the default
branch, so the caller has to be changed there even when `branchToPr` is another
branch.
