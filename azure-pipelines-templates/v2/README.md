# SDK-style class library templates

Templates in this directory build SDK-style projects. Existing templates outside
this directory remain available for legacy projects.

For one package, use `class-lib-build.yml` to build, optionally test, pack,
sign, publish artifacts and feeds, and create the GitHub release. Set `solution`,
`buildConfiguration`, `buildPlatform`, and `nugetPackageName` as for the
existing templates. `packageId` must match both the project's package ID and
`nugetPackageName`, which the release template uses to find its asset.
For example:

```yaml
variables:
  solution: 'Example.sln'
  buildConfiguration: 'Release'
  buildPlatform: 'Any CPU'
  nugetPackageName: 'nanoFramework.Example'

steps:
- template: azure-pipelines-templates/v2/class-lib-build.yml@templates
  parameters:
    project: 'src/Example/Example.csproj'
    packageId: 'nanoFramework.Example'
    sonarCloudProject: 'example-project'
```

For multiple packages or custom ordering, use `class-lib-build-only.yml`
followed by one `class-lib-package.yml` invocation per project and
`class-lib-publish.yml`. Include `create-github-release.yml` separately when
required. SDK resolution uses the consumer repository's NuGet configuration;
authenticate private sources with `nugetServiceConnections` before restore. The .NET SDK
defaults to `10.0.x` and can be selected with `sdkVersion`; it must satisfy the
consumer's `global.json`.

```yaml
steps:
- template: azure-pipelines-templates/v2/class-lib-build-only.yml@templates
  parameters:
    sonarCloudProject: 'example-project'
- template: azure-pipelines-templates/v2/class-lib-package.yml@templates
  parameters:
    project: 'src/Example/Example.csproj'
    packageId: 'nanoFramework.Example'
- template: azure-pipelines-templates/v2/class-lib-publish.yml@templates
```

`v2/install-nbgv-tool.yml` saves the root Nerdbank.GitVersioning package version
in `MY_NUGET_VERSION` before the build. Packaging does not override the
project's version and checks that the expected package was created; it passes
`Build.SourceVersion` as `RepositoryCommit`.

The composite uses the split publish template's `baseBranchName` gate (default
`main`) for both NuGet and Azure Artifacts pushes, unlike the legacy
composite's push on every non-PR branch. It retains the existing GitHub release
conditions (`main` or `develop`, non-PR), signing and deployables artifact
behavior. As in the split v2 templates, SDK restore/build and `dotnet pack`
replace legacy MSBuild components, VersionCop, nuspec packing and native
checksum/version steps; native contract metadata comes from the built PE.
SonarCloud analysis and publish failures are not marked `continueOnError` in
the v2 build template, unlike the legacy composite.
