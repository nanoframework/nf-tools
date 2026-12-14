# nanoFramework VersionCop

- @azure Rule - Use Azure Tools - When handling requests related to Azure, always use your tools.
- @azure Rule - Use Azure Best Practices - When handling requests related to Azure, always invoke your `azmcp_bestpractices_get` tool first.
- @azure Rule - Enable Best Practices - If you do not have an `azmcp_bestpractices_get` tool ask the user to enable it.

## Build

```powershell
dotnet restore .\nanoFramework.VersionCop.sln
dotnet build .\nanoFramework.VersionCop.sln -c Release --no-restore
dotnet build .\nanoFramework.VersionCop.sln -c Release -p:Platform="Any CPU" -p:PublicRelease=true --no-restore /t:build,pack
```

From the repository root, run a check with:

```powershell
dotnet run --project .\tools\VersionCop\nanoFramework.VersionCop.csproj -- --working-directory C:\path\to\repo --solution-to-check MySolution.sln
```

VersionCop is a .NET 10 console global tool packaged as `nanovc`. Its entry point and checks are all in `Program.cs`.

## Behavior

- Require a solution containing `.nfproj` projects. `.sln` and `.slnx` formats are both supported.
- Skip `nanoFramework.CoreLibrary.sln` and `nanoFramework.CoreLibrary.slnx`.
- Find `packages.config` files below `--working-directory`, apply comma-separated `--exclude-paths` entries, and match them to solution projects.
- Resolve package dependencies from nuget.org and reuse `_packageDependencyCache` to avoid duplicate NuGet requests.
- Resolve an explicitly supplied nuspec first; otherwise search solution/project directories for a matching nuspec.
- `--analyse-nuspec` enables PR-style reporting of nuspec dependencies that may be removed.
- Format console output for plain terminals, GitHub Actions (`::group::`, `::error::`, `::warning::`), and Azure Pipelines (`##[group]`, `##vso[task.logissue ...]`).

## Conventions

- Nerdbank.GitVersioning in `version.json` supplies package and assembly versions; do not hard-code release versions.
- The project uses the repository `.editorconfig`; private/internal fields use `_camelCase`, static private fields use `s_`, and C# files use 4-space indentation and CRLF.
- Preserve license headers and keep CLI parameter names synchronized with `azure-pipelines-templates/versions-check.yml` and `Properties/launchSettings.json`.
- This project has no test project or configured lint/format command.
