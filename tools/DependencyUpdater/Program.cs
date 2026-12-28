//
// Copyright (c) .NET Foundation and Contributors
// See LICENSE file in the project root for full license information.
//

using System.CommandLine;
using System.Text;

namespace nanoFramework.Tools.DependencyUpdater;

internal static class Program
{
    private static Task<int> Main(string[] args)
    {
        // ensure console output supports UTF-8
        Console.OutputEncoding = Encoding.UTF8;

        var targets = new Argument<string[]>("args") { Description = "Solutions to update or repositories to update, according to '--solutions-to-check' or '--repos-to-update'." };
        var workingDirectory = new Option<string>("--working-directory") { Description = "Working directory. Defaults to the current directory." };
        var stablePackages = new Option<bool>("--stable-packages") { Description = "Only update to stable versions." };
        var previewPackages = new Option<bool>("--preview-packages") { Description = "Update to preview versions too. By default only packages already on a preview version move to newer previews." };
        var solutionsToCheck = new Option<bool>("--solutions-to-check") { Description = "Update the listed .sln or .slnx solutions. When neither workflow option is specified, use the only solution in the working directory." };
        var reposToUpdate = new Option<bool>("--repos-to-update") { Description = "Clone and update the listed repositories." };
        var exclusionList = new Option<string>("--exclusion-list") { Description = "Solution names to exclude from the update. Comma separated, name only." };
        var branchToPr = new Option<string>("--branch-to-pr") { Description = "Branch to submit the PR to.", DefaultValueFactory = _ => "main" };
        var gitHubUser = new Option<string>("--git-hub-user") { Description = "GitHub user, for commits and authentication.", DefaultValueFactory = _ => "nfbot" };
        var gitHubEmail = new Option<string>("--git-hub-email") { Description = "Email for the commits.", DefaultValueFactory = _ => "nanoframework@outlook.com" };
        var nugetConfig = new Option<string>("--nuget-config") { Description = "NuGet.Config to use instead of the default ones." };
        var repoOwner = new Option<string>("--repo-owner") { Description = "GitHub repository owner. Defaults to the owner of the 'origin' remote." };
        var gitHubAuth = new Option<string>("--git-hub-auth") { Description = "GitHub token. Defaults to the GITHUB_TOKEN environment variable." };
        // "--use-token-for-clone" is the name passed by the nanodu GitHub Action
        var useTokenForClone = new Option<bool>("--use-git-token-for-clone", "--use-token-for-clone") { Description = "Clone with the token, for private repositories." };
        var localUpdate = new Option<bool>("--local-update") { Description = "Update the files only: no commit, push or PR." };

        var rootCommand = new RootCommand(".NET nanoFramework tool to update the NuGet dependencies of SDK-style projects.")
        {
            targets, workingDirectory, stablePackages, previewPackages, solutionsToCheck, reposToUpdate, exclusionList,
            branchToPr, gitHubUser, gitHubEmail, nugetConfig, repoOwner, gitHubAuth, useTokenForClone, localUpdate
        };

        rootCommand.SetAction((result, _) => Updater.RunAsync(new UpdaterOptions
        {
            WorkingDirectory = Path.GetFullPath(result.GetValue(workingDirectory) is { Length: > 0 } folder ? folder : Environment.CurrentDirectory),
            StablePackages = result.GetValue(stablePackages),
            PreviewPackages = result.GetValue(previewPackages),
            SolutionsToCheck = result.GetValue(solutionsToCheck),
            ReposToUpdate = result.GetValue(reposToUpdate),
            Targets = Updater.SplitLines(result.GetValue(targets) ?? []),
            ExclusionList = result.GetValue(exclusionList)?.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries) ?? [],
            BranchToPr = result.GetValue(branchToPr)!,
            GitHubUser = result.GetValue(gitHubUser)!,
            GitHubEmail = result.GetValue(gitHubEmail)!,
            NuGetConfig = result.GetValue(nugetConfig),
            RepositoryOwner = result.GetValue(repoOwner),
            GitHubAuth = result.GetValue(gitHubAuth),
            UseTokenForClone = result.GetValue(useTokenForClone),
            LocalUpdate = result.GetValue(localUpdate)
        }));

        return rootCommand.Parse(args).InvokeAsync();
    }
}
