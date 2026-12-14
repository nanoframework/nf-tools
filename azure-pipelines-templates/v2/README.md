# SDK-style class library templates

Templates in this directory build SDK-style projects. Existing templates outside
this directory remain available for legacy projects.

Use `class-lib-build-only.yml` followed by one `class-lib-package.yml` invocation
per project and `class-lib-publish.yml`. Set `solution`, `buildConfiguration`,
`buildPlatform`, and `nugetPackageName` as for the existing templates. SDK
resolution uses the consumer repository's NuGet configuration; authenticate
private sources with `nugetServiceConnections` before restore. The .NET SDK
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

`class-lib-publish.yml` retains the existing split template's `baseBranchName`
gate. Include `create-github-release.yml` separately when required.
