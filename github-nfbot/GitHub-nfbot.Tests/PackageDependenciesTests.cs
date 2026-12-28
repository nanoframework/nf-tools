//
// Copyright (c) .NET Foundation and Contributors
// See LICENSE file in the project root for full license information.
//

using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using nanoFramework.Tools.GitHub;

namespace GitHub_nfbot.Tests
{
    [TestClass]
    public class PackageDependenciesTests
    {
        private const string _library = "<PackageId>nanoFramework.Lib</PackageId>";

        [TestMethod]
        public void ChangedDependencyIsDetected()
        {
            Assert.IsTrue(PackageDependencies.HaveChanged(
                Project(_library, Reference("nanoFramework.CoreLibrary", "1.0.0")),
                Project(_library, Reference("nanoFramework.CoreLibrary", "1.0.1"))));
        }

        [TestMethod]
        [DataRow("<PrivateAssets>all</PrivateAssets>", "")]
        [DataRow("", " PrivateAssets=\"all\"")]
        public void DevelopmentDependencyIsIgnored(string element, string attribute)
        {
            string Sdk(string version) => $"<PackageReference Include=\"Nerdbank.GitVersioning\" Version=\"{version}\"{attribute}>{element}</PackageReference>";

            Assert.IsFalse(PackageDependencies.HaveChanged(Project(_library, Sdk("3.0.0")), Project(_library, Sdk("3.0.1"))));
        }

        [TestMethod]
        public void ProjectWithoutPackageIdIsIgnored()
        {
            Assert.IsFalse(PackageDependencies.HaveChanged(
                Project("", Reference("nanoFramework.Test.Sdk", "1.0.0")),
                Project("", Reference("nanoFramework.Test.Sdk", "1.0.1"))));
        }

        [TestMethod]
        public void ReorderedDependenciesAreNotAChange()
        {
            Assert.IsFalse(PackageDependencies.HaveChanged(
                Project(_library, Reference("a", "1.0.0") + Reference("b", "1.0.0")),
                Project(_library, Reference("b", "1.0.0") + Reference("a", "1.0.0"))));
        }

        [TestMethod]
        [DataRow("2.0.0-preview.1", true)]
        [DataRow("2.0.0", false)]
        public void FindsPreviewDependencies(string version, bool expected)
        {
            var dependencies = PackageDependencies.Read(Project(_library, Reference("a", version)));

            Assert.AreEqual(expected, PackageDependencies.HasPreview(dependencies));
        }

        private static string Reference(string id, string version) => $"<PackageReference Include=\"{id}\" Version=\"{version}\" />";

        // project files are usually saved with a byte order mark
        private static byte[] Project(string properties, string references)
        {
            string xml = $"<Project Sdk=\"nanoFramework.NET.Sdk/1.0.0-preview.38\"><PropertyGroup>{properties}</PropertyGroup><ItemGroup>{references}</ItemGroup></Project>";
            byte[] preamble = Encoding.UTF8.GetPreamble();
            byte[] content = Encoding.UTF8.GetBytes(xml);
            byte[] result = new byte[preamble.Length + content.Length];
            preamble.CopyTo(result, 0);
            content.CopyTo(result, preamble.Length);
            return result;
        }
    }
}
