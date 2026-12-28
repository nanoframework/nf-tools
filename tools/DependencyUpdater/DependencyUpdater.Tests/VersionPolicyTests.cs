//
// Copyright (c) .NET Foundation and Contributors
// See LICENSE file in the project root for full license information.
//

using nanoFramework.Tools.DependencyUpdater;
using NuGet.Versioning;

namespace DependencyUpdater.Tests;

[TestClass]
public class VersionPolicyTests
{
    private static readonly NuGetVersion[] _versions = new[] { "1.0.0", "1.1.0", "2.0.0-alpha.1", "1.2.0-preview.9", "1.2.0-preview.10" }
        .Select(NuGetVersion.Parse)
        .ToArray();

    [TestMethod]
    [DataRow("1.0.0", "FollowCurrent", false, "1.1.0")]
    [DataRow("1.2.0-preview.9", "FollowCurrent", false, "1.2.0-preview.10")]
    [DataRow("1.0.0-preview.1", "FollowCurrent", false, "1.2.0-preview.10")]
    [DataRow("1.0.0", "Preview", false, "1.2.0-preview.10")]
    [DataRow("1.0.0", "Preview", true, "1.1.0")]
    [DataRow("1.0.0-preview.1", "Stable", false, "1.1.0")]
    [DataRow("1.1.0", "FollowCurrent", false, null)]
    [DataRow("1.2.0-preview.10", "Stable", false, null)]
    [DataRow("3.0.0", "Preview", false, null)]
    public void SelectsVersion(string current, string mode, bool isDevelopmentDependency, string? expected)
    {
        var selected = VersionPolicy.Select(NuGetVersion.Parse(current), _versions, Enum.Parse<PrereleaseMode>(mode), isDevelopmentDependency);

        Assert.AreEqual(expected, selected?.ToNormalizedString());
    }
}
