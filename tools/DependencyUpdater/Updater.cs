//
// Copyright (c) .NET Foundation and Contributors
// See LICENSE file in the project root for full license information.
//

using System.Text;

namespace nanoFramework.Tools.DependencyUpdater;

internal sealed class UpdaterOptions
{
    public required string WorkingDirectory { get; init; }
    public bool StablePackages { get; init; }
    public bool PreviewPackages { get; init; }
    public bool SolutionsToCheck { get; init; }
    public bool ReposToUpdate { get; init; }
    public IReadOnlyList<string> Targets { get; init; } = [];
    public IReadOnlyList<string> ExclusionList { get; init; } = [];
    public string BranchToPr { get; init; } = "main";
    public string GitHubUser { get; init; } = "nfbot";
    public string GitHubEmail { get; init; } = "nanoframework@outlook.com";
    public string? NuGetConfig { get; init; }
    public string? RepositoryOwner { get; init; }
    public string? GitHubAuth { get; init; }
    public bool UseTokenForClone { get; init; }
    public bool LocalUpdate { get; init; }
}

internal static class Updater
{
    internal static async Task<int> RunAsync(UpdaterOptions options)
    {
        try
        {
            if (options.StablePackages && options.PreviewPackages)
            {
                throw new UpdaterException("Cannot specify both stable and preview packages.");
            }

            if (options.SolutionsToCheck && options.ReposToUpdate)
            {
                throw new UpdaterException("Cannot specify both '--solutions-to-check' and '--repos-to-update'.");
            }

            if (!Directory.Exists(options.WorkingDirectory))
            {
                throw new UpdaterException($"Directory not found: {options.WorkingDirectory}");
            }

            if (!options.ReposToUpdate)
            {
                await UpdateRepositoryAsync(options, options.WorkingDirectory, options.Targets, options.RepositoryOwner);
                return 0;
            }

            return await UpdateRepositoriesAsync(options);
        }
        catch (Exception ex)
        {
            Log.Error(ex is UpdaterException ? ex.Message : ex.ToString());
            return 1;
        }
    }

    // the GitHub Action passes lists as a single argument with one item per line
    internal static IReadOnlyList<string> SplitLines(IEnumerable<string> arguments)
    {
        return arguments
            .SelectMany(a => a.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            .Select(a => a.Trim('\''))
            .ToList();
    }

    private static async Task<int> UpdateRepositoriesAsync(UpdaterOptions options)
    {
        int exitCode = 0;

        foreach (string repository in options.Targets)
        {
            Log.Info($"{Environment.NewLine}Processing repository: {repository}");

            try
            {
                string owner = options.RepositoryOwner
                    ?? PullRequestPublisher.ParseRemote(await CommandLineTool.RunAsync("git", options.WorkingDirectory, "remote", "get-url", "origin")).Owner;
                string credentials = options.UseTokenForClone ? $"{GetToken(options)}@" : "";

                await CommandLineTool.RunAsync(
                    "git",
                    options.WorkingDirectory,
                    "clone", "--depth", "1", "--branch", options.BranchToPr, $"https://{credentials}github.com/{owner}/{repository}", repository);

                string folder = Path.Combine(options.WorkingDirectory, repository);
                var solutions = Directory.GetFiles(folder).Where(SolutionFile.IsSolutionFile).ToList();

                await UpdateRepositoryAsync(options, folder, solutions, options.RepositoryOwner);
            }
            catch (Exception ex)
            {
                // carry on with the other repositories
                Log.Error($"{repository}: {ex.Message}");
                exitCode = 1;
            }
        }

        return exitCode;
    }

    private static async Task UpdateRepositoryAsync(UpdaterOptions options, string folder, IReadOnlyList<string> targets, string? owner)
    {
        // fail before touching any file
        string? token = options.LocalUpdate ? null : GetToken(options);

        var solutions = SolutionFile.Find(folder, targets)
            .Where(s => !options.ExclusionList.Contains(Path.GetFileNameWithoutExtension(s), StringComparer.OrdinalIgnoreCase))
            .ToList();

        var mode = options.StablePackages ? PrereleaseMode.Stable
            : options.PreviewPackages ? PrereleaseMode.Preview
            : PrereleaseMode.FollowCurrent;

        string? configFile = ResolveNuGetConfig(folder, options.NuGetConfig);
        var updates = new List<PackageUpdate>();

        foreach (string solution in solutions)
        {
            Log.Info($"{Environment.NewLine}Processing solution: {Path.GetFileName(solution)}");

            using var source = new NuGetVersionSource(Path.GetDirectoryName(solution)!, configFile);
            var result = await new SolutionUpdater(source, mode).UpdateAsync(solution);

            if (result.Updates.Count == 0)
            {
                Log.Info("  Nothing to update.");
                continue;
            }

            await RestoreAsync(solution, configFile);
            updates.AddRange(result.Updates);
        }

        if (updates.Count == 0 || options.LocalUpdate)
        {
            return;
        }

        // same formats as nanodu 1.x
        string credentials = string.IsNullOrEmpty(options.GitHubAuth) ? $"{options.GitHubUser}:{token}" : $"x-access-token:{token}";

        await new PullRequestPublisher(new PublishOptions(
            options.BranchToPr,
            options.GitHubUser,
            options.GitHubEmail,
            token!,
            $"basic {Convert.ToBase64String(Encoding.UTF8.GetBytes(credentials))}",
            owner)).PublishAsync(folder, updates);
    }

    // updates the lock files, which CI restores in locked mode
    private static async Task RestoreAsync(string solution, string? configFile)
    {
        Log.Info("  Restoring packages and updating lock files...");

        string[] arguments = ["restore", solution, "--force-evaluate", "-p:RestoreLockedMode=false"];

        if (configFile is not null)
        {
            arguments = [.. arguments, "--configfile", configFile];
        }

        await CommandLineTool.RunAsync("dotnet", Path.GetDirectoryName(solution)!, arguments);
    }

    private static string? ResolveNuGetConfig(string folder, string? nugetConfig)
    {
        if (string.IsNullOrEmpty(nugetConfig))
        {
            return null;
        }

        // relative to the current directory first, then to the repository
        string path = File.Exists(nugetConfig) ? Path.GetFullPath(nugetConfig) : Path.GetFullPath(Path.Combine(folder, nugetConfig));

        return File.Exists(path) ? path : throw new UpdaterException($"NuGet config file not found: {nugetConfig}");
    }

    private static string GetToken(UpdaterOptions options)
    {
        string? token = string.IsNullOrEmpty(options.GitHubAuth) ? Environment.GetEnvironmentVariable("GITHUB_TOKEN") : options.GitHubAuth;

        return string.IsNullOrEmpty(token)
            ? throw new UpdaterException("No GitHub token: set GITHUB_TOKEN or '--git-hub-auth', or use '--local-update'.")
            : token;
    }
}
