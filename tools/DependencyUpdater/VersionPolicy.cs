//
// Copyright (c) .NET Foundation and Contributors
// See LICENSE file in the project root for full license information.
//

using NuGet.Versioning;

namespace nanoFramework.Tools.DependencyUpdater;

internal enum PrereleaseMode
{
    /// <summary>
    /// Prereleases are considered only for packages that are already on one.
    /// </summary>
    FollowCurrent,

    /// <summary>
    /// Prereleases are considered for all packages, except development dependencies on a stable version.
    /// </summary>
    Preview,

    /// <summary>
    /// Only stable versions.
    /// </summary>
    Stable
}

internal static class VersionPolicy
{
    /// <summary>
    /// Picks the version to update to.
    /// </summary>
    /// <returns>The version, or <see langword="null"/> if there is nothing newer. Never downgrades.</returns>
    internal static NuGetVersion? Select(
        NuGetVersion current,
        IEnumerable<NuGetVersion> listedVersions,
        PrereleaseMode mode,
        bool isDevelopmentDependency)
    {
        bool allowPrerelease = mode switch
        {
            PrereleaseMode.Stable => false,
            PrereleaseMode.Preview => current.IsPrerelease || !isDevelopmentDependency,
            _ => current.IsPrerelease
        };

        return listedVersions
            .Where(v => v > current
                        && (allowPrerelease || !v.IsPrerelease)
                        && !v.Release.Contains("alpha", StringComparison.OrdinalIgnoreCase))
            .Max();
    }
}
