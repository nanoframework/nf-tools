//
// Copyright (c) .NET Foundation and Contributors
// See LICENSE file in the project root for full license information.
//

using NuGet.Configuration;
using NuGet.Protocol;
using NuGet.Protocol.Core.Types;
using NuGet.Versioning;

namespace nanoFramework.Tools.DependencyUpdater;

internal interface IPackageVersionSource
{
    /// <summary>
    /// All listed versions of a package, prereleases included.
    /// </summary>
    Task<IReadOnlyList<NuGetVersion>> GetListedVersionsAsync(string packageId);
}

/// <summary>
/// Queries the package sources of the NuGet configuration, with their credentials and source mapping.
/// </summary>
internal sealed class NuGetVersionSource : IPackageVersionSource, IDisposable
{
    private readonly List<SourceRepository> _repositories;
    private readonly PackageSourceMapping _mapping;

    // the HTTP cache would hide a package published a few minutes ago
    private readonly SourceCacheContext _cache = new() { NoCache = true };

    /// <param name="folder">Folder to start looking for NuGet.Config files.</param>
    /// <param name="configFile">NuGet.Config to use instead of the default ones.</param>
    public NuGetVersionSource(string folder, string? configFile)
    {
        ISettings settings = configFile is null
            ? Settings.LoadDefaultSettings(folder)
            : Settings.LoadSpecificSettings(Path.GetDirectoryName(configFile)!, Path.GetFileName(configFile));

        _repositories = new PackageSourceProvider(settings)
            .LoadPackageSources()
            .Where(s => s.IsEnabled)
            .Select(s => Repository.Factory.GetCoreV3(s))
            .ToList();

        _mapping = PackageSourceMapping.GetPackageSourceMapping(settings);
    }

    public async Task<IReadOnlyList<NuGetVersion>> GetListedVersionsAsync(string packageId)
    {
        IEnumerable<SourceRepository> repositories = _repositories;

        if (_mapping.IsEnabled)
        {
            var names = _mapping.GetConfiguredPackageSources(packageId);
            repositories = repositories.Where(r => names.Contains(r.PackageSource.Name, StringComparer.OrdinalIgnoreCase));
        }

        var versions = new HashSet<NuGetVersion>();

        foreach (var repository in repositories)
        {
            var resource = await repository.GetResourceAsync<PackageMetadataResource>()
                ?? throw new UpdaterException($"Package source '{repository.PackageSource.Name}' can't be queried.");

            var metadata = await resource.GetMetadataAsync(
                packageId,
                includePrerelease: true,
                includeUnlisted: false,
                _cache,
                NuGet.Common.NullLogger.Instance,
                CancellationToken.None);

            versions.UnionWith(metadata.Where(m => m.IsListed).Select(m => m.Identity.Version));
        }

        return versions.ToList();
    }

    public void Dispose() => _cache.Dispose();
}
