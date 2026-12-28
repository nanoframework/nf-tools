//
// Copyright (c) .NET Foundation and Contributors
// See LICENSE file in the project root for full license information.
//

namespace nanoFramework.Tools.DependencyUpdater;

/// <summary>
/// Console output, using the logging commands of GitHub Actions and Azure Pipelines when running there.
/// </summary>
internal static class Log
{
    private static readonly bool _isGitHubActions = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GITHUB_ACTIONS"));
    private static readonly bool _isAzurePipelines = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SYSTEM_TEAMFOUNDATIONCOLLECTIONURI"));

    internal static void Info(string message) => Console.WriteLine(message);

    internal static void Notice(string message) => Write("::notice::", "", message);

    internal static void Warning(string message) => Write("::warning::", "##vso[task.logissue type=warning]", message, "WARNING: ");

    internal static void Error(string message) => Write("::error::", "##vso[task.logissue type=error]", message, "ERROR: ");

    private static void Write(string gitHubPrefix, string azurePrefix, string message, string prefix = "")
    {
        Console.WriteLine($"{(_isGitHubActions ? gitHubPrefix : _isAzurePipelines ? azurePrefix : prefix)}{message}");
    }
}
