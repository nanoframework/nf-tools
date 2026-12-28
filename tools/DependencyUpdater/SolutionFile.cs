//
// Copyright (c) .NET Foundation and Contributors
// See LICENSE file in the project root for full license information.
//

using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace nanoFramework.Tools.DependencyUpdater;

internal static partial class SolutionFile
{
    [GeneratedRegex("""^Project\("[^"]*"\)\s*=\s*"[^"]*",\s*"(?<path>[^"]+)" """, RegexOptions.Multiline | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex SlnProject();

    internal static bool IsSolutionFile(string path)
    {
        return path.EndsWith(".sln", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Full paths of the projects listed in a .sln or .slnx file.
    /// </summary>
    internal static IReadOnlyList<string> GetProjects(string solutionPath)
    {
        IEnumerable<string> projects = solutionPath.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase)
            ? XDocument.Load(solutionPath).Descendants("Project").Select(p => p.Attribute("Path")?.Value).OfType<string>()
            : SlnProject().Matches(File.ReadAllText(solutionPath)).Select(m => m.Groups["path"].Value);

        string folder = Path.GetDirectoryName(Path.GetFullPath(solutionPath))!;

        return projects
            .Where(p => p.EndsWith("proj", StringComparison.OrdinalIgnoreCase))
            .Select(p => Path.GetFullPath(Path.Combine(folder, p.Replace('\\', '/'))))
            .ToList();
    }

    /// <summary>
    /// Solutions to update: the named ones (wildcards allowed), or the only one in the working directory.
    /// </summary>
    internal static IReadOnlyList<string> Find(string workingDirectory, IReadOnlyCollection<string> names)
    {
        if (names.Count == 0)
        {
            var solutions = Directory.GetFiles(workingDirectory).Where(IsSolutionFile).ToList();

            return solutions.Count switch
            {
                1 => solutions,
                0 => throw new UpdaterException($"No solution found in '{workingDirectory}'. Specify '--solutions-to-check' or '--repos-to-update'."),
                _ => throw new UpdaterException($"Multiple solution files found in '{workingDirectory}'. Specify the solution to update with '--solutions-to-check'.")
            };
        }

        var result = new List<string>();

        foreach (string name in names)
        {
            string[] found = Path.IsPathRooted(name)
                ? (File.Exists(name) ? [name] : [])
                : Directory.GetFiles(workingDirectory, name, SearchOption.AllDirectories).Where(IsSolutionFile).ToArray();

            if (found.Length == 0)
            {
                throw new UpdaterException($"Solution not found: {name}");
            }

            result.AddRange(found);
        }

        return result.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
}
