# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

Build, run, behaviour and convention notes are shared with Copilot. Edit them there, not here:

@.github/copilot-instructions.md

## Verifying changes

There are no tests. Run the tool against a real nanoFramework repository, both without and with `--analyse-nuspec`, and check the exit code (0 pass, 1 fail). `Properties/launchSettings.json` holds example arguments with machine-specific paths. Cover `.sln` and `.slnx` when touching project matching.

## How a check flows (`Program.cs`)

- The loop is driven by `packages.config` files, not by the solution's projects. Each one is matched back to a `.nfproj` by directory: a regex for `.sln`, XML for `.slnx`. These are separate code paths.
- The first project that fails returns 1, so later projects are not checked.
- nfproj check (`IsPackageReferencedInProject`): first looks for `packages\<Id>.<Version>`, then falls back to matching the `Reference`/`HintPath` name, with or without the `nanoFramework.` prefix. The fallback ignores the version.
- Nuspec check: runs only when the nuspec ID matches the project's `AssemblyName`. If no project gets its nuspec checked, the run fails. `$version$` is replaced with a dummy version before parsing.
- A package not listed in the nuspec passes if `FindDependency` finds it as a transitive dependency of a listed one. This recursion is the subtlest part of the tool.
- Write log output through `WriteGroupStart`, `WriteGroupEnd`, `WriteError` and `WriteWarning`, which handle the CI-specific formats.

## Release impact

- Consumers install the latest `nanovc` from NuGet (`azure-pipelines-templates/versions-check.yml`, and the [nanovc GitHub Action](https://github.com/nanoframework/nanovc)), so a published change reaches nanoFramework repositories without any change on their side.
- `azure-pipelines.yml` builds, signs and publishes this tool. Its `Build_VersionCop` job is triggered by any changed file under `tools/VersionCop`, documentation included.
