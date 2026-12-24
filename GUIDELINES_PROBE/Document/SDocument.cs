using System.Text.RegularExpressions;

namespace GUIDELINES_PROBE.Document;

/// <summary>Reads the repository's documents. Every path is relative to its root, with forward slashes.</summary>
public static partial class SDocument
{
    /// <summary>The nearest folder above the running probe that holds the solution.</summary>
    public static DirectoryInfo Repository()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);

        while (!File.Exists(Path.Combine(folder.FullName, StrDocument.SolutionFile)))
        {
            folder = folder.Parent ?? throw new DirectoryNotFoundException("The probe does not run inside the repository.");
        }

        return folder;
    }

    /// <summary>The text of every published document, by its path.</summary>
    public static IReadOnlyDictionary<string, string> DocumentsOf(DirectoryInfo repository) =>
        PathsOf(repository)
            .Where(path => path.EndsWith(".md", StringComparison.Ordinal))
            .Where(path => StrDocument.RootDocuments.Contains(path)
                || path.StartsWith(StrDocument.Guidelines + "/", StringComparison.Ordinal))
            .ToDictionary(path => path, path => File.ReadAllText(Path.Combine(repository.FullName, path)));

    /// <summary>
    /// Every published file and folder, as it is spelt on disk: a link that differs only in
    /// case opens on Windows and is dead on GitHub.
    /// </summary>
    public static IReadOnlySet<string> PathsOf(DirectoryInfo repository) =>
        PublishedUnder(repository)
            .Select(entry => Path.GetRelativePath(repository.FullName, entry.FullName).Replace('\\', '/'))
            .Append(".")
            .ToHashSet(StringComparer.Ordinal);

    /// <summary>The document without its fenced blocks, whose text is an example.</summary>
    public static string WithoutFences(string text) => Fence().Replace(text, "");

    private static IEnumerable<FileSystemInfo> PublishedUnder(DirectoryInfo folder) =>
        folder.EnumerateFileSystemInfos()
            .Where(entry => !StrDocument.UnpublishedFolders.Contains(entry.Name))
            .SelectMany(entry => entry is DirectoryInfo inner ? PublishedUnder(inner).Prepend(entry) : [entry]);

    [GeneratedRegex(@"^[ \t]*(?<mark>`{3,}|~{3,})[\s\S]*?^[ \t]*\k<mark>[ \t]*\r?$", RegexOptions.Multiline)]
    private static partial Regex Fence();
}
