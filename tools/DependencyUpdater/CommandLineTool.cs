//
// Copyright (c) .NET Foundation and Contributors
// See LICENSE file in the project root for full license information.
//

using CliWrap;
using CliWrap.Buffered;

namespace nanoFramework.Tools.DependencyUpdater;

internal static class CommandLineTool
{
    /// <summary>
    /// Runs a program and returns its output. The arguments are not logged, as they may carry a token.
    /// </summary>
    internal static async Task<string> RunAsync(string program, string workingDirectory, params string[] arguments)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(10));

        var result = await Cli.Wrap(program)
            .WithArguments(arguments)
            .WithWorkingDirectory(workingDirectory)
            .WithValidation(CommandResultValidation.None)
            .ExecuteBufferedAsync(timeout.Token);

        if (result.ExitCode != 0)
        {
            string command = arguments.FirstOrDefault(a => !a.StartsWith('-') && !a.Contains('=')) ?? "";
            throw new UpdaterException($"'{program} {command}' exited with code {result.ExitCode}:{Environment.NewLine}{result.StandardOutput}{result.StandardError}");
        }

        return result.StandardOutput;
    }
}
