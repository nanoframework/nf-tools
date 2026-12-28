//
// Copyright (c) .NET Foundation and Contributors
// See LICENSE file in the project root for full license information.
//

using nanoFramework.Tools.DependencyUpdater;

namespace DependencyUpdater.Tests;

[TestClass]
public class PullRequestTests
{
    [TestMethod]
    public void DescriptionFollowsTheBotContract()
    {
        var update = new PackageUpdate("nanoFramework.CoreLibrary", "1.0.0", "1.0.1", false);

        var (title, body) = PullRequestPublisher.Describe([update, update]);

        Assert.AreEqual("Update 1 NuGet dependencies", title);
        Assert.AreEqual(
            "Bumps nanoFramework.CoreLibrary from 1.0.0 to 1.0.1</br>\n[version update]\n\n### :warning: This is an automated update. :warning:\n",
            body);
    }

    [TestMethod]
    public void BuildIsSkippedOnlyForDevelopmentDependencies()
    {
        var development = new PackageUpdate("Nerdbank.GitVersioning", "1.0.0", "1.0.1", true);
        var shipping = new PackageUpdate("nanoFramework.CoreLibrary", "1.0.0", "1.0.1", false);

        Assert.IsTrue(PullRequestPublisher.OnlyDevelopmentDependencies([development]));
        Assert.IsFalse(PullRequestPublisher.OnlyDevelopmentDependencies([development, shipping]));
    }

    [TestMethod]
    [DataRow("https://github.com/nanoframework/System.Collections")]
    [DataRow("https://github.com/nanoframework/System.Collections.git\n")]
    [DataRow("https://token@github.com/nanoframework/System.Collections.git")]
    [DataRow("git@github.com:nanoframework/System.Collections.git")]
    public void ParsesRemote(string url)
    {
        Assert.AreEqual(("nanoframework", "System.Collections"), PullRequestPublisher.ParseRemote(url));
    }

    [TestMethod]
    public void SplitsListsGivenAsOneArgument()
    {
        CollectionAssert.AreEqual(new[] { "a.slnx", "b.slnx" }, Updater.SplitLines(["'a.slnx'\r\nb.slnx\n"]).ToArray());
    }
}
