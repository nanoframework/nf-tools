//
// Copyright (c) .NET Foundation and Contributors
// See LICENSE file in the project root for full license information.
//

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace nanoFramework.Tools.GitHub
{
    /// <summary>
    /// Dependencies that a SDK-style project puts in its NuGet package.
    /// </summary>
    internal static class PackageDependencies
    {
        /// <summary>
        /// Gets the dependencies of the package, leaving out the development ones (PrivateAssets=all).
        /// </summary>
        /// <param name="projectContent">Content of the project file.</param>
        /// <returns>The dependencies, or <see langword="null"/> if the project doesn't declare a PackageId.</returns>
        internal static IReadOnlyCollection<string> Read(byte[] projectContent)
        {
            // loading from a stream takes care of the byte order mark
            using var stream = new MemoryStream(projectContent);
            var elements = XDocument.Load(stream).Descendants().ToList();

            if (!elements.Any(e => e.Name.LocalName == "PackageId"))
            {
                return null;
            }

            return elements
                .Where(e => e.Name.LocalName == "PackageReference"
                            && !string.Equals(GetValue(e, "PrivateAssets"), "all", StringComparison.OrdinalIgnoreCase))
                .Select(e => $"{GetValue(e, "Include")}/{GetValue(e, "Version")}")
                .OrderBy(d => d, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        internal static bool HaveChanged(byte[] before, byte[] after)
        {
            var newDependencies = Read(after);

            return newDependencies != null
                && !newDependencies.SequenceEqual(Read(before) ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
        }

        internal static bool HasPreview(IEnumerable<string> dependencies)
        {
            return dependencies.Any(d => d.Contains("-preview", StringComparison.OrdinalIgnoreCase));
        }

        // MSBuild metadata can be an attribute or a child element
        private static string GetValue(XElement element, string name)
        {
            return element.Attribute(name)?.Value
                ?? element.Elements().FirstOrDefault(e => e.Name.LocalName == name)?.Value;
        }
    }
}
