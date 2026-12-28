//
// Copyright (c) .NET Foundation and Contributors
// See LICENSE file in the project root for full license information.
//

using System.Text;
using System.Text.RegularExpressions;
using Octokit;

namespace nanoFramework.Tools.DependencyUpdater;

internal sealed record PublishOptions(string BaseBranch, string User, string Email, string Token, string AuthorizationHeader, string? RepositoryOwner);

/// <summary>
/// Commits the updates and opens the pull request. Title and body are what nfbot expects.
/// </summary>
internal sealed partial class PullRequestPublisher(PublishOptions options)
{
    internal const string SkipBuildLabel = "CI: SKIP BUILD";

    [GeneratedRegex(@"github\.com[/:](?<owner>[^/]+)/(?<name>[^/\s]+?)(\.git)?/?\s*$")]
    private static partial Regex GitHubRemote();

    internal static (string Owner, string Name) ParseRemote(string url)
    {
        var match = GitHubRemote().Match(url);

        return match.Success
            ? (match.Groups["owner"].Value, match.Groups["name"].Value)
            : throw new UpdaterException("The 'origin' remote is not a GitHub repository.");
    }

    /// <summary>
    /// The same package update in several projects counts once.
    /// </summary>
    internal static (string Title, string Body) Describe(IEnumerable<PackageUpdate> updates)
    {
        var lines = updates.Select(u => $"Bumps {u.Id} from {u.From} to {u.To}</br>").Distinct().ToList();
        var body = new StringBuilder();

        lines.ForEach(l => body.Append(l));

        // nfbot relies on this tag
        body.Append("\n[version update]\n\n");
        body.Append("### :warning: This is an automated update. :warning:\n");

        return ($"Update {lines.Count} NuGet dependencies", body.ToString());
    }

    internal static bool OnlyDevelopmentDependencies(IEnumerable<PackageUpdate> updates) => updates.All(u => u.IsDevelopmentDependency);

    internal async Task PublishAsync(string repositoryFolder, IReadOnlyCollection<PackageUpdate> updates)
    {
        Task<string> Git(params string[] arguments) => CommandLineTool.RunAsync("git", repositoryFolder, arguments);

        var (remoteOwner, repository) = ParseRemote(await Git("remote", "get-url", "origin"));
        string owner = options.RepositoryOwner ?? remoteOwner;

        var client = new GitHubClient(new ProductHeaderValue("nanodu")) { Credentials = new Credentials(options.Token) };
        var (title, body) = Describe(updates);

        var openPullRequests = await client.PullRequest.GetAllForRepository(owner, repository, new PullRequestRequest { State = ItemStateFilter.Open });
        var existing = openPullRequests.FirstOrDefault(p => p.Title == title && p.Body == body && p.Base.Ref == options.BaseBranch);

        if (existing is not null)
        {
            Log.Info($"PR already exists: #{existing.Number}, skipping creation.");
            return;
        }

        // brackets, as in 'github-actions[bot]', are not valid in a branch name
        string branch = $"{options.User.Replace("[", "").Replace("]", "")}/update-dependencies/{Guid.NewGuid()}";

        await Git("checkout", "-b", branch);
        await Git("add", "--update", "--", ".", ":(exclude)*.runsettings");
        await Git("-c", $"user.name={options.User}", "-c", $"user.email={options.Email}", "commit", "-m", title, "-m", body);
        await Git("-c", $"http.extraheader=AUTHORIZATION: {options.AuthorizationHeader}", "push", "--set-upstream", "origin", branch);

        var pullRequest = await client.PullRequest.Create(owner, repository, new NewPullRequest(title, $"{remoteOwner}:{branch}", options.BaseBranch) { Body = body });

        Log.Notice($"Pull request created: #{pullRequest.Number} in {owner}/{repository}");

        if (OnlyDevelopmentDependencies(updates))
        {
            await client.Issue.Labels.AddToIssue(owner, repository, pullRequest.Number, [SkipBuildLabel]);
        }
    }
}
