# nanodu

.NET tool that updates the NuGet dependencies of SDK-style .NET nanoFramework projects (`nanoFramework.NET.Sdk`, `PackageReference`, `packages.lock.json`).

For `.nfproj` and `packages.config` projects use nanodu 1.x, in [v1](https://github.com/nanoframework/nf-tools/tree/main/tools/DependencyUpdater/v1).

```powershell
dotnet tool install --global nanodu --version 2.*
```

## What it does

1. Reads the `.sln` or `.slnx` and each nanoFramework `.csproj` in it.
2. Looks up the listed versions of each package on the sources of the NuGet configuration.
3. Rewrites the version text in the project files. Nothing else in them changes.
4. Restores the solution, updating the lock files.
5. Commits, pushes and opens a pull request.

## Usage

Update the only solution in the current folder, without committing anything:

```powershell
nanodu --local-update
```

Update a solution and open a pull request against `develop`:

```powershell
nanodu --solutions-to-check MyLibrary.slnx --branch-to-pr develop
```

| Option | Description |
|---|---|
| `--solutions-to-check` | Update the listed solutions. Without it, the only solution in the working directory. |
| `--repos-to-update` | Clone and update the listed repositories. |
| `--working-directory` | Defaults to the current directory. |
| `--exclusion-list` | Solution names to skip, comma separated. |
| `--preview-packages` | Move to preview versions too. |
| `--stable-packages` | Only move to stable versions. |
| `--nuget-config` | NuGet.Config to use instead of the default ones. |
| `--local-update` | Update the files only: no commit, push or pull request. |
| `--branch-to-pr` | Target branch of the pull request. Default `main`. |
| `--git-hub-auth` | GitHub token. Defaults to `GITHUB_TOKEN`. |
| `--git-hub-user`, `--git-hub-email` | Commit author. |
| `--repo-owner` | Defaults to the owner of the `origin` remote. |
| `--use-git-token-for-clone` | Clone private repositories with the token. |

## Versions

- A package on a preview version moves to newer previews and stable versions. A package on a stable version only moves to stable ones.
- With `--preview-packages` every package moves to previews, except development dependencies (`PrivateAssets=all`) on a stable version.
- It never downgrades and never picks `alpha` versions.
- The `nanoFramework.NET.Sdk` version is not updated.

## Not supported

The tool stops, without changing anything, on:

- central package management and `VersionOverride`;
- version ranges, floating versions and properties;
- `PackageReference` in `Directory.Build.props` or `Directory.Build.targets`;
- a package that no configured source has.

## Pull request

The title is `Update N NuGet dependencies` and the body lists each change, followed by `[version update]`, which nfbot relies on. When only development dependencies changed, the `CI: SKIP BUILD` label is added.
