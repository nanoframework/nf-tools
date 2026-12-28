//
// Copyright (c) .NET Foundation and Contributors
// See LICENSE file in the project root for full license information.
//

using System.Text;
using nanoFramework.Tools.DependencyUpdater;

namespace DependencyUpdater.Tests;

[TestClass]
public class ProjectFileTests
{
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void UpdateOnlyChangesTheVersionText(bool byteOrderMark)
    {
        using var folder = new TestFolder();
        string content = TestFolder.Project(
            "    <!-- café 1.0.0 -->\r\n" +
            "    <PackageReference Include=\"a\"   Version='1.0.0' /><PackageReference Include=\"b\" Version=\"1.0.0\" />\r\n" +
            "    <PackageReference Include=\"c\">\r\n      <Version>1.0.0</Version>\r\n      <PrivateAssets>all</PrivateAssets>\r\n    </PackageReference>");
        string path = folder.Write("Lib.csproj", content, byteOrderMark);

        var project = ProjectFile.Load(path);
        project.Update(project.References.Select(r => (r, "10.0.0-preview.2")));

        byte[] expected = Encoding.UTF8.GetBytes(content.Replace("Version='1.0.0'", "Version='10.0.0-preview.2'")
            .Replace("Version=\"1.0.0\"", "Version=\"10.0.0-preview.2\"")
            .Replace("<Version>1.0.0<", "<Version>10.0.0-preview.2<"));
        CollectionAssert.AreEqual(byteOrderMark ? [.. Encoding.UTF8.Preamble, .. expected] : expected, File.ReadAllBytes(path));
        Assert.IsTrue(project.References.Single(r => r.Id == "c").IsDevelopmentDependency);
        Assert.IsFalse(project.References.Single(r => r.Id == "a").IsDevelopmentDependency);
    }

    [TestMethod]
    [DataRow("<Project Sdk=\"nanoFramework.NET.Sdk/1.0.0\" />", true)]
    [DataRow("<Project Sdk=\"nanoFramework.NET.Sdk\" />", true)]
    [DataRow("<Project><Sdk Name=\"nanoFramework.NET.Sdk\" Version=\"1.0.0\" /></Project>", true)]
    [DataRow("<Project Sdk=\"Microsoft.NET.Sdk\" />", false)]
    public void DetectsNanoFrameworkProjects(string content, bool expected)
    {
        using var folder = new TestFolder();

        Assert.AreEqual(expected, ProjectFile.Load(folder.Write("Lib.csproj", content)).IsNanoFramework);
    }

    [TestMethod]
    [DataRow("<PackageReference Include=\"a\" />")]
    [DataRow("<PackageReference Include=\"a\" VersionOverride=\"1.0.0\" />")]
    [DataRow("<PackageReference Include=\"a\" Version=\" 1.0.0 \" />")]
    public void RejectsWhatCannotBeUpdated(string reference)
    {
        using var folder = new TestFolder();
        string path = folder.Write("Lib.csproj", TestFolder.Project(reference));

        Assert.ThrowsExactly<UpdaterException>(() => ProjectFile.Load(path));
    }
}
