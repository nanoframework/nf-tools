//
// Copyright (c) .NET Foundation and Contributors
// See LICENSE file in the project root for full license information.
//

using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace nanoFramework.Tools.DependencyUpdater;

/// <summary>
/// A PackageReference of a project.
/// </summary>
/// <param name="Id">Package id.</param>
/// <param name="Version">Version, as written in the project.</param>
/// <param name="IsDevelopmentDependency">Set when the reference has PrivateAssets=all.</param>
/// <param name="Offset">Position of the version text in the file.</param>
internal sealed record ProjectReferenceEntry(string Id, string Version, bool IsDevelopmentDependency, int Offset);

/// <summary>
/// SDK-style project file. Edits replace the version text only, so the rest of the file is untouched.
/// </summary>
internal sealed class ProjectFile
{
    private const string _nanoSdk = "nanoFramework.NET.Sdk";

    private string _content;
    private readonly bool _hasByteOrderMark;

    public string Path { get; }

    public bool IsNanoFramework { get; private set; }

    public IReadOnlyList<ProjectReferenceEntry> References { get; private set; } = [];

    private ProjectFile(string path, string content, bool hasByteOrderMark)
    {
        Path = path;
        _content = content;
        _hasByteOrderMark = hasByteOrderMark;
    }

    internal static ProjectFile Load(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        bool hasByteOrderMark = bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble);
        int start = hasByteOrderMark ? Encoding.UTF8.Preamble.Length : 0;

        var project = new ProjectFile(
            path,
            new UTF8Encoding(false, true).GetString(bytes, start, bytes.Length - start),
            hasByteOrderMark);
        project.Parse();

        return project;
    }

    /// <summary>
    /// Writes new versions for the given references and saves the file.
    /// </summary>
    internal void Update(IEnumerable<(ProjectReferenceEntry Reference, string NewVersion)> changes)
    {
        var builder = new StringBuilder(_content);

        // from the end, so the positions of the pending changes stay valid
        foreach (var (reference, newVersion) in changes.OrderByDescending(c => c.Reference.Offset))
        {
            builder.Remove(reference.Offset, reference.Version.Length);
            builder.Insert(reference.Offset, newVersion);
        }

        _content = builder.ToString();
        File.WriteAllText(Path, _content, new UTF8Encoding(_hasByteOrderMark));
        Parse();
    }

    private void Parse()
    {
        var document = XDocument.Parse(_content, LoadOptions.SetLineInfo);
        var elements = document.Descendants().ToList();
        var lineStarts = new List<int> { 0 };

        for (int i = 0; i < _content.Length; i++)
        {
            if (_content[i] == '\n')
            {
                lineStarts.Add(i + 1);
            }
        }

        int OffsetOf(IXmlLineInfo info) => lineStarts[info.LineNumber - 1] + info.LinePosition - 1;

        // either <Project Sdk="name/version"> or <Sdk Name="name" />
        IsNanoFramework = (document.Root?.Attribute("Sdk")?.Value.Split(';') ?? [])
            .Concat(elements.Where(e => e.Name.LocalName == "Sdk").Select(e => e.Attribute("Name")?.Value ?? ""))
            .Any(sdk => sdk.Trim().Split('/')[0].Equals(_nanoSdk, StringComparison.OrdinalIgnoreCase));

        var references = new List<ProjectReferenceEntry>();

        foreach (var element in elements.Where(e => e.Name.LocalName == "PackageReference"))
        {
            string? id = element.Attribute("Include")?.Value ?? element.Attribute("Update")?.Value;

            if (id is null)
            {
                continue;
            }

            if (GetMetadata(element, "VersionOverride") is not null)
            {
                throw Unsupported(id, "uses VersionOverride (central package management)");
            }

            string value;
            int offset;

            if (element.Attribute("Version") is { } attribute)
            {
                value = attribute.Value;
                int equals = _content.IndexOf('=', OffsetOf(attribute));
                offset = _content.IndexOfAny(['"', '\''], equals) + 1;
            }
            else if (element.Elements().FirstOrDefault(e => e.Name.LocalName == "Version") is { } child)
            {
                value = child.Value;
                offset = _content.IndexOf('>', OffsetOf(child)) + 1;
            }
            else if (element.Attribute("Update") is not null)
            {
                // only changes other metadata of a reference
                continue;
            }
            else
            {
                throw Unsupported(id, "has no version (central package management is not supported)");
            }

            // entities or surrounding white space would make the text differ from the value
            if (value.Length == 0 || string.CompareOrdinal(_content, offset, value, 0, value.Length) != 0 || value != value.Trim())
            {
                throw Unsupported(id, "has a version that can't be edited in place");
            }

            references.Add(new ProjectReferenceEntry(
                id,
                value,
                string.Equals(GetMetadata(element, "PrivateAssets"), "all", StringComparison.OrdinalIgnoreCase),
                offset));
        }

        References = references;
    }

    private UpdaterException Unsupported(string id, string reason) => new($"{Path}: PackageReference '{id}' {reason}.");

    // MSBuild metadata can be an attribute or a child element
    private static string? GetMetadata(XElement element, string name)
    {
        return element.Attribute(name)?.Value
            ?? element.Elements().FirstOrDefault(e => e.Name.LocalName == name)?.Value;
    }
}
