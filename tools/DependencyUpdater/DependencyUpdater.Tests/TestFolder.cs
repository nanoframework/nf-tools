//
// Copyright (c) .NET Foundation and Contributors
// See LICENSE file in the project root for full license information.
//

using System.Text;

namespace DependencyUpdater.Tests;

/// <summary>
/// Temporary folder with project files.
/// </summary>
internal sealed class TestFolder : IDisposable
{
    internal string Root { get; } = Directory.CreateTempSubdirectory("nanodu-").FullName;

    internal string Write(string relativePath, string content, bool byteOrderMark = false)
    {
        string path = Path.Combine(Root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content, new UTF8Encoding(byteOrderMark));

        return path;
    }

    internal static string Project(string items, string sdk = "nanoFramework.NET.Sdk/1.0.0-preview.38")
    {
        return $"<Project Sdk=\"{sdk}\">\r\n  <ItemGroup>\r\n{items}\r\n  </ItemGroup>\r\n</Project>\r\n";
    }

    public void Dispose() => Directory.Delete(Root, true);
}
