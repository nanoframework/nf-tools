//
// Copyright (c) .NET Foundation and Contributors
// See LICENSE file in the project root for full license information.
//

using System.Collections.Concurrent;
using NuGet.Versioning;

namespace nanoFramework.Tools.DependencyUpdater;

internal sealed record PackageUpdate(string Id, string From, string To, bool IsDevelopmentDependency);

internal sealed record SolutionUpdate(IReadOnlyList<PackageUpdate> Updates, IReadOnlyList<string> ChangedProjects);

/// <summary>
/// Updates the PackageReference versions of the nanoFramework projects of a solution.
/// </summary>
internal sealed class SolutionUpdater(IPackageVersionSource source, PrereleaseMode mode)
{
    internal async Task<SolutionUpdate> UpdateAsync(string solutionPath)
    {
        var projects = LoadProjects(solutionPath);

        // one lookup per package, no matter how many projects use it
        var versions = await GetVersionsAsync(projects.SelectMany(p => p.References).Select(r => r.Id));

        var updates = new List<PackageUpdate>();
        var changedProjects = new List<string>();

        foreach (var project in projects)
        {
            var changes = new List<(ProjectReferenceEntry, string)>();

            foreach (var reference in project.References)
            {
                var target = VersionPolicy.Select(
                    NuGetVersion.Parse(reference.Version),
                    versions[reference.Id],
                    mode,
                    reference.IsDevelopmentDependency);

                if (target is null)
                {
                    continue;
                }

                string newVersion = target.ToNormalizedString();
                changes.Add((reference, newVersion));
                updates.Add(new PackageUpdate(reference.Id, reference.Version, newVersion, reference.IsDevelopmentDependency));
                Log.Info($"  {Path.GetFileName(project.Path)}: {reference.Id} {reference.Version} -> {newVersion}");
            }

            if (changes.Count > 0)
            {
                project.Update(changes);
                changedProjects.Add(project.Path);
            }
        }

        return new SolutionUpdate(updates, changedProjects);
    }

    // everything is read and checked here, so nothing is written if any project can't be handled
    private static List<ProjectFile> LoadProjects(string solutionPath)
    {
        var paths = SolutionFile.GetProjects(solutionPath);

        if (paths.Any(p => p.EndsWith(".nfproj", StringComparison.OrdinalIgnoreCase)))
        {
            Log.Warning(".nfproj projects are not supported and are skipped. Use nanodu 1.x for those.");
        }

        var projects = new List<ProjectFile>();

        foreach (string path in paths.Where(p => p.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)))
        {
            var project = ProjectFile.Load(path);

            if (!project.IsNanoFramework)
            {
                Log.Info($"  {Path.GetFileName(path)}: not a nanoFramework project, skipped");
                continue;
            }

            foreach (var reference in project.References)
            {
                if (!NuGetVersion.TryParse(reference.Version, out _))
                {
                    throw new UpdaterException($"{path}: version '{reference.Version}' of '{reference.Id}' is not supported. Ranges, floating versions and properties can't be updated.");
                }
            }

            projects.Add(project);
        }

        if (projects.Count == 0)
        {
            throw new UpdaterException($"No SDK-style nanoFramework project in '{solutionPath}'. For .nfproj solutions use nanodu 1.x.");
        }

        CheckSharedFiles(Path.GetDirectoryName(Path.GetFullPath(solutionPath))!, projects);

        return projects;
    }

    // references declared in shared files would silently stay outdated
    private static void CheckSharedFiles(string solutionFolder, IEnumerable<ProjectFile> projects)
    {
        foreach (var project in projects)
        {
            for (var folder = new DirectoryInfo(Path.GetDirectoryName(project.Path)!); folder is not null; folder = folder.Parent)
            {
                foreach (string name in new[] { "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props" })
                {
                    string file = Path.Combine(folder.FullName, name);

                    if (File.Exists(file)
                        && System.Xml.Linq.XDocument.Load(file).Descendants().Any(e => e.Name.LocalName is "PackageReference" or "PackageVersion" or "GlobalPackageReference"))
                    {
                        throw new UpdaterException($"{file}: package versions in shared files are not supported.");
                    }
                }

                if (string.Equals(folder.FullName, solutionFolder, StringComparison.OrdinalIgnoreCase))
                {
                    break;
                }
            }
        }
    }

    private async Task<IReadOnlyDictionary<string, IReadOnlyList<NuGetVersion>>> GetVersionsAsync(IEnumerable<string> packageIds)
    {
        var result = new ConcurrentDictionary<string, IReadOnlyList<NuGetVersion>>(StringComparer.OrdinalIgnoreCase);

        await Parallel.ForEachAsync(
            packageIds.Distinct(StringComparer.OrdinalIgnoreCase),
            new ParallelOptions { MaxDegreeOfParallelism = 8 },
            async (id, _) => result[id] = await source.GetListedVersionsAsync(id));

        var unresolved = result.Where(r => r.Value.Count == 0).Select(r => r.Key).Order().ToList();

        if (unresolved.Count > 0)
        {
            throw new UpdaterException($"Package(s) not found on the configured sources: {string.Join(", ", unresolved)}");
        }

        return result;
    }
}
