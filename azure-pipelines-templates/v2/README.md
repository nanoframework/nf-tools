# SDK-style class library pipeline templates

Templates in this directory build SDK-style projects with multi-stage pipelines.
Existing templates outside this directory remain available for legacy projects.

## Usage

`class-lib-pipeline.yml` is a complete pipeline, used with `extends`. The
consumer repository only declares its triggers, the `templates` repository
resource and what is specific to the library:

```yaml
trigger:
  branches:
    include:
      - main
      - develop
      - release-*

pr:
  autoCancel: true

resources:
  repositories:
    - repository: templates
      type: github
      name: nanoframework/nf-tools
      endpoint: nanoframework
      ref: refs/heads/main

extends:
  template: azure-pipelines-templates/v2/class-lib-pipeline.yml@templates
  parameters:
    solution: 'nanoFramework.Example.sln'
    packages:
      - project: 'nanoFramework.Example\Example.csproj'
        packageId: 'nanoFramework.Example'
    sonarCloudProject: 'nanoframework_lib-Example'
```

## Parameters

| Parameter | Default | Notes |
|---|---|---|
| `solution` | required | |
| `packages` | required | list of `{ project, packageId }`, one package is produced and pushed per entry |
| `nugetPackageName` | first `packageId` | package used when updating dependents |
| `sonarCloudProject` | `dummy-key` | |
| `skipSonarCloudAnalysis` | `false` | |
| `buildConfiguration` | `Release` | |
| `sdkVersion` | `10.0.x` | must satisfy the consumer's `global.json` |
| `nugetServiceConnections` | empty | to authenticate private sources before restore |
| `nugetConfigPath` | empty | |
| `runUnitTests` | `false` | the `CI: Skip Unit Tests` PR label skips the tests |
| `unitTestRunsettings` | `.runsettings` at the repository root | |
| `unitTestAdaptersPath` | empty | |
| `minimumExpectedTests` | `0` | |
| `testAgainstInterpreterPr` | `false` | use the nanoCLR built by the PR in `[tested against nanoframework/nf-interpreter#N]` |
| `localClrRunsettings` | `local_clr.runsettings` at the repository root | used with that nanoCLR |
| `publishBranches` | `develop` and `main` (full ref names) | branches that sign, push and release |
| `signClientVersion` | `0.9.1-beta.26608.1` | version of the `sign` .NET tool |
| `dependentRepositories` | empty | one repository per line |
| `updateDependentsSteps` | empty | extra steps after updating dependents |
| `vmImage` | `windows-latest` | failure reporting always runs on `ubuntu-latest` |

The template sets the `DOTNET_NOLOGO`, `solution`, `buildConfiguration`,
`buildPlatform` and `nugetPackageName` variables.

`updateDependentsSteps` run in the `Update_Dependents` job, with the repository
checked out and the package version in `$(NUGET_VERSION)`.

Builds of `publishBranches`, except PRs, also set `PublicRelease` to `true`, so the
package version, tag and release title don't have the commit hash, even if the
branch is missing from `publicReleaseRefSpec` in the consumer's `version.json`.
All other builds follow `version.json`.

The `sign-client-credentials` variable group is linked only by the signing job,
consumers must not link it. Discord failure reporting is included.

## Stages

| Stage | Runs when |
|---|---|
| `Prepare_Release` | `StartReleaseCandidate` is `true`, not on a `v*` tag |
| `Build` | not a `v*` tag, `StartReleaseCandidate` or `UPDATE_DEPENDENTS` run. Builds, tests, packs and publishes the deployables |
| `Release_Publish` | `Build` succeeded on a publish branch, not a PR. Signs, pushes to NuGet and Azure Artifacts, creates the GitHub release |
| `Update_Dependents` | `v*` tag, `UPDATE_DEPENDENTS` run, or a commit on a publish branch with `***UPDATE_DEPENDENTS***`. Only present with `dependentRepositories` or `updateDependentsSteps` |
| `Report_Build_Failure` | any of the above failed |

The signing, push and release steps are separate jobs, so re-running the failed
ones does not repeat those that succeeded.

## Layout

- `class-lib-pipeline.yml`: variables and stages.
- `stages/`: one template per stage.
- `steps/`: the steps the stages are made of.
- `install-nbgv-tool.yml`: saves the root Nerdbank.GitVersioning package version
  in `MY_NUGET_VERSION` before the build, and fails if a public release version
  has the commit hash. Packaging does not override the
  project's version and checks that the expected package was created.
