//
// Copyright (c) .NET Foundation and Contributors
// See LICENSE file in the project root for full license information.
//

using nanoFramework.Tools.DependencyUpdater;
using NuGet.Versioning;

namespace DependencyUpdater.Tests;

[TestClass]
public class SolutionUpdaterTests
{
    private const string _oldReference = "<PackageReference Include=\"nanoFramework.CoreLibrary\" Version=\"1.0.0\" />";

    private sealed class FakeSource(params string[] versions) : IPackageVersionSource
    {
        internal List<string> Lookups { get; } = [];

        public Task<IReadOnlyList<NuGetVersion>> GetListedVersionsAsync(string packageId)
        {
            lock (Lookups)
            {
                Lookups.Add(packageId);
            }

            return Task.FromResult<IReadOnlyList<NuGetVersion>>(versions.Select(NuGetVersion.Parse).ToList());
        }
    }

    [TestMethod]
    [DataRow("Solution.slnx", "<Solution><Folder Name=\"/Tests/\"><Project Path=\"Tests/T/T.csproj\" /></Folder><Project Path=\"Lib/Lib.csproj\" /></Solution>")]
    [DataRow("Solution.sln", "Project(\"{9A19103F-16F7-4668-BE54-9A1E7A4F7556}\") = \"T\", \"Tests\\T\\T.csproj\", \"{1}\"\r\nEndProject\r\nProject(\"{9A19103F-16F7-4668-BE54-9A1E7A4F7556}\") = \"Lib\", \"Lib\\Lib.csproj\", \"{2}\"\r\nEndProject\r\n")]
    public async Task UpdatesAllProjectsLookingUpEachPackageOnce(string name, string content)
    {
        using var folder = new TestFolder();
        string library = folder.Write("Lib/Lib.csproj", TestFolder.Project(_oldReference));
        string test = folder.Write("Tests/T/T.csproj", TestFolder.Project(_oldReference));
        var source = new FakeSource("1.0.0", "1.0.1");

        var result = await new SolutionUpdater(source, PrereleaseMode.FollowCurrent).UpdateAsync(folder.Write(name, content));

        Assert.AreEqual(1, source.Lookups.Count);
        Assert.AreEqual(2, result.ChangedProjects.Count);
        StringAssert.Contains(File.ReadAllText(library), "Version=\"1.0.1\"");
        StringAssert.Contains(File.ReadAllText(test), "Version=\"1.0.1\"");
    }

    [TestMethod]
    public async Task LeavesOtherProjectsAlone()
    {
        using var folder = new TestFolder();
        folder.Write("Lib/Lib.csproj", TestFolder.Project(_oldReference));
        string host = folder.Write("Host/Host.csproj", TestFolder.Project(_oldReference, "Microsoft.NET.Sdk"));
        string solution = folder.Write("S.slnx", "<Solution><Project Path=\"Lib/Lib.csproj\" /><Project Path=\"Host/Host.csproj\" /></Solution>");

        var result = await new SolutionUpdater(new FakeSource("1.0.1"), PrereleaseMode.FollowCurrent).UpdateAsync(solution);

        Assert.AreEqual(1, result.ChangedProjects.Count);
        StringAssert.Contains(File.ReadAllText(host), "Version=\"1.0.0\"");
    }

    [TestMethod]
    [DataRow("<PackageReference Include=\"b\" Version=\"1.*\" />")]
    [DataRow("<PackageReference Include=\"b\" Version=\"[1.0.0]\" />")]
    [DataRow("<PackageReference Include=\"b\" Version=\"$(Version)\" />")]
    public async Task WritesNothingWhenAnyProjectCannotBeHandled(string unsupported)
    {
        using var folder = new TestFolder();
        string library = folder.Write("Lib/Lib.csproj", TestFolder.Project(_oldReference));
        folder.Write("Other/Other.csproj", TestFolder.Project(unsupported));
        string solution = folder.Write("S.slnx", "<Solution><Project Path=\"Lib/Lib.csproj\" /><Project Path=\"Other/Other.csproj\" /></Solution>");
        var updater = new SolutionUpdater(new FakeSource("9.0.0"), PrereleaseMode.FollowCurrent);

        await Assert.ThrowsExactlyAsync<UpdaterException>(() => updater.UpdateAsync(solution));

        StringAssert.Contains(File.ReadAllText(library), "Version=\"1.0.0\"");
    }

    [TestMethod]
    public async Task FailsOnUnknownPackage()
    {
        using var folder = new TestFolder();
        folder.Write("Lib/Lib.csproj", TestFolder.Project(_oldReference));
        string solution = folder.Write("S.slnx", "<Solution><Project Path=\"Lib/Lib.csproj\" /></Solution>");
        var updater = new SolutionUpdater(new FakeSource(), PrereleaseMode.FollowCurrent);

        await Assert.ThrowsExactlyAsync<UpdaterException>(() => updater.UpdateAsync(solution));
    }

    [TestMethod]
    public async Task FailsOnLegacySolution()
    {
        using var folder = new TestFolder();
        string solution = folder.Write("S.slnx", "<Solution><Project Path=\"Lib/Lib.nfproj\" /></Solution>");
        var updater = new SolutionUpdater(new FakeSource("1.0.0"), PrereleaseMode.FollowCurrent);

        await Assert.ThrowsExactlyAsync<UpdaterException>(() => updater.UpdateAsync(solution));
    }

    [TestMethod]
    public async Task FailsOnVersionsInSharedFiles()
    {
        using var folder = new TestFolder();
        folder.Write("Lib/Lib.csproj", TestFolder.Project(_oldReference));
        folder.Write("Directory.Build.props", TestFolder.Project(_oldReference));
        string solution = folder.Write("S.slnx", "<Solution><Project Path=\"Lib/Lib.csproj\" /></Solution>");
        var updater = new SolutionUpdater(new FakeSource("1.0.1"), PrereleaseMode.FollowCurrent);

        await Assert.ThrowsExactlyAsync<UpdaterException>(() => updater.UpdateAsync(solution));
    }
}
