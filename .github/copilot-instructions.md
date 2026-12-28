# nanoFramework nf-tools

## Build and test

- Prerequisite: use a Windows environment for .NET projects and Azure/Visual Studio tooling. VersionCop and DependencyUpdater target `net10.0`; the GitHub bot targets `net8.0`; the profiler targets `net6.0-windows`.
- Restore and build VersionCop:
  ```powershell
  dotnet restore .\tools\VersionCop\nanoFramework.VersionCop.sln
  dotnet build .\tools\VersionCop\nanoFramework.VersionCop.sln -c Release --no-restore
  ```
- Build and pack VersionCop exactly as CI does:
  ```powershell
  dotnet build .\tools\VersionCop\nanoFramework.VersionCop.sln -c Release -p:Platform="Any CPU" -p:PublicRelease=true --no-restore /t:build,pack
  ```
- Run one VersionCop check against a solution:
  ```powershell
  dotnet run --project .\tools\VersionCop\nanoFramework.VersionCop.csproj -- --working-directory C:\path\to\repo --solution-to-check MySolution.sln
  ```
  Add `--analyse-nuspec` for PR-style nuspec dependency analysis or `--exclude-paths path1,path2` to omit matching package config locations.
- Run the GitHub bot tests:
  ```powershell
  dotnet test .\github-nfbot\GitHub-nfbot.Tests\GitHub-nfbot.Tests.csproj --configuration Release
  ```
- Run a single GitHub bot MSTest:
  ```powershell
  dotnet test .\github-nfbot\GitHub-nfbot.Tests\GitHub-nfbot.Tests.csproj --filter "FullyQualifiedName=GitHub_nfbot.Tests.IssueSupportNoticeTests.TestMethodName"
  ```
- Run the DependencyUpdater tests:
  ```powershell
  dotnet test .\tools\DependencyUpdater\v1\DependencyUpdater.Tests\DependencyUpdater.Tests.csproj --configuration Release
  ```
- Run one DependencyUpdater MSTest:
  ```powershell
  dotnet test .\tools\DependencyUpdater\v1\DependencyUpdater.Tests\DependencyUpdater.Tests.csproj --filter "FullyQualifiedName=Namespace.ClassName.TestMethodName"
  ```
- Replace `Namespace.ClassName.TestMethodName` with the fully qualified name reported by the test class. There is currently no test project or configured formatter/linter for VersionCop.
- CI for VersionCop and other tools is split by changed paths in `azure-pipelines.yml`; Release builds use Nerdbank.GitVersioning and require `-p:PublicRelease=true` for public package versions.

## Architecture

- The repository contains independent tool and automation projects rather than one shared application:
  - `tools/VersionCop` is a NuGet-backed console global tool (`nanovc`) that parses `.sln`/`.slnx` solutions, matches `.nfproj` projects to `packages.config`, and compares package/nuspec declarations with NuGet dependency data.
  - `tools/DependencyUpdater` is the `nanodu` global tool for previewing and applying dependency changes across solutions/repositories.
  - `tools/Profiler` is a Windows desktop profiler targeting `net6.0-windows`.
  - `github-nfbot` is a GitHub automation Azure Function plus MSTest coverage.
  - `AzureDevOps` contains Azure DevOps extension/task sources, with `TaskInstallMSBuildComponents` using PowerShell 5.1-compatible scripts.
- VersionCop has a deliberately small public surface: `Program.cs` contains the console entry point and all checks. It validates that a solution contains `.nfproj` projects, supports both `.sln` and `.slnx`, resolves packages from nuget.org, caches dependency metadata, and reports CI-specific GitHub Actions/Azure Pipelines log annotations.
- Nuspec handling is part of the VersionCop workflow: callers can provide `--nuspec-file`; otherwise the tool searches the solution and project directories for matching nuspec files. `--analyse-nuspec` identifies declarations that may be removable during PR validation.
- Azure pipelines consume the packaged `nanovc` tool from `azure-pipelines-templates/versions-check.yml`; release packaging and signing live in `azure-pipelines.yml`.
- `azure-pipelines-templates/v2` contains SDK-style class-library templates: `class-lib-build-only.yml` restores and builds, `class-lib-package.yml` packs one previously built project with `dotnet pack --no-build`, and `class-lib-publish.yml` wraps the existing split publish template. See its `README.md` for usage.
- Repository versioning is controlled by Nerdbank.GitVersioning data in `tools/VersionCop/version.json`; do not hard-code release versions.

## Conventions

- Follow `.editorconfig`: 4-space indentation and CRLF for repository text files, UTF-8 BOM for C# where configured, braces and namespace names as already established, and private/internal fields prefixed `_`.
- Preserve the license headers from neighboring C# and workflow files.
- VersionCop CLI parameters are System.CommandLine `RootCommand` options declared in `Main` and passed to `Run`. Add or rename an option only with a matching description and PowerShell/Azure template call updates.
- NuGet lookups and package caches in VersionCop belong in the existing static cache flow; do not introduce repeated resolution for packages already represented in `_packageDependencyCache`.
- Preserve the CoreLibrary special case and `.nfproj` requirement. `nanoFramework.CoreLibrary.sln`/`.slnx` is intentionally skipped; other solutions without `.nfproj` projects fail.
- Search package config locations under the working directory, but honor `--exclude-paths` as comma-separated absolute paths or relative path segments.
- Keep output suitable for three environments: plain console, GitHub Actions (`::group::`, `::error::`, `::warning::`), and Azure Pipelines (`##[group]`, `##vso[task.logissue ...]`).
- CI workflow path filters are significant: changes under `tools/VersionCop` trigger the VersionCop Azure pipeline job, while Azure DevOps task publishing is triggered only for its manifest/task paths.
- Preserve the existing non-`v2` templates for legacy pipelines. The SDK-only `v2` templates do not install legacy nanoFramework MSBuild components or run VersionCop.
- For Azure-related changes, use Azure tooling and Azure deployment best practices.
