using System.Text.RegularExpressions;
using GUIDELINES_PROBE.Document;

namespace GUIDELINES_PROBE.Link;

/// <summary>
/// Names every internal link that opens nothing (ADR-002), and every guideline that is too
/// far from the entry point to be found.
/// </summary>
public static partial class SLink
{
    /// <summary>The internal links of a document; an address on the web is not one.</summary>
    public static IReadOnlyList<StrTarget> TargetsOf(string document, string text) =>
    [
        .. from Match link in Link().Matches(InlineCode().Replace(SDocument.WithoutFences(text), "code"))
           let written = link.Groups["target"].Value
           where !WebAddress().IsMatch(written)
           let parts = written.Split('#', 2)
           select new StrTarget(written, Resolved(document, parts[0]), parts.ElementAtOrDefault(1) ?? ""),
    ];

    public static IReadOnlyList<string> DeadLinks(IReadOnlyDictionary<string, string> documents, IReadOnlySet<string> paths) =>
    [
        .. from document in documents
           from target in TargetsOf(document.Key, document.Value)
           where !paths.Contains(target.Path) || !HasAnchor(documents, target)
           select $"{document.Key} -> {target.Written}",
    ];

    /// <summary>The guidelines more than <see cref="StrLink.MaxDistance"/> links from the entry point.</summary>
    public static IReadOnlyList<string> Unreachable(IReadOnlyDictionary<string, string> documents)
    {
        HashSet<string> reached = [StrDocument.EntryPoint];

        for (var distance = 0; distance < StrLink.MaxDistance; distance++)
        {
            reached.UnionWith([.. reached.SelectMany(document => DocumentsLinkedFrom(document, documents))]);
        }

        return
        [
            .. documents.Keys
                .Where(document => document.StartsWith(StrDocument.Guidelines + "/", StringComparison.Ordinal))
                .Where(document => !reached.Contains(document)),
        ];
    }

    private static IEnumerable<string> DocumentsLinkedFrom(string document, IReadOnlyDictionary<string, string> documents) =>
        TargetsOf(document, documents[document])
            .Select(target => DocumentAt(target.Path, documents))
            .Where(documents.ContainsKey);

    /// <summary>A link to a folder opens its index.</summary>
    private static string DocumentAt(string path, IReadOnlyDictionary<string, string> documents) =>
        documents.ContainsKey(path) ? path : $"{path}/{StrDocument.Index}";

    // An anchor is checked where the gate can read it: a line of a source file has no heading.
    private static bool HasAnchor(IReadOnlyDictionary<string, string> documents, StrTarget target) =>
        target.Anchor.Length == 0
        || !documents.TryGetValue(DocumentAt(target.Path, documents), out var text)
        || AnchorsOf(text).Contains(target.Anchor);

    /// <summary>The anchors GitHub gives a document: its headings, and the ones written by hand.</summary>
    private static IReadOnlySet<string> AnchorsOf(string text)
    {
        var body = SDocument.WithoutFences(text);

        var headings = Heading().Matches(body)
            .Select(heading => SlugOf(heading.Groups["title"].Value))
            .GroupBy(slug => slug)
            .SelectMany(same => same.Select((slug, index) => index == 0 ? slug : $"{slug}-{index}"));

        return headings
            .Concat(WrittenAnchor().Matches(body).Select(anchor => anchor.Groups["id"].Value))
            .ToHashSet(StringComparer.Ordinal);
    }

    private static string SlugOf(string title)
    {
        var shown = Link().Replace(title, link => link.Groups["label"].Value);

        return NotInSlug().Replace(shown.Trim().ToLowerInvariant(), "").Replace(' ', '-');
    }

    // The parts are walked by hand so that a link climbing out of the repository stays visible
    // as a leading "..", which no published path has.
    private static string Resolved(string document, string path)
    {
        if (path.Length == 0)
        {
            return document;
        }

        var steps = new List<string>(document.Split('/')[..^1]);

        foreach (var part in Uri.UnescapeDataString(path).Split('/').Where(part => part is not ("" or ".")))
        {
            if (part == ".." && steps.Count > 0 && steps[^1] != "..")
            {
                steps.RemoveAt(steps.Count - 1);
                continue;
            }

            steps.Add(part);
        }

        return steps.Count == 0 ? "." : string.Join('/', steps);
    }

    [GeneratedRegex(@"\[(?<label>[^\[\]]*)\]\((?<target>[^()\s]+)(?:\s+""[^""]*"")?\)")]
    private static partial Regex Link();

    [GeneratedRegex(@"`[^`\n]+`")]
    private static partial Regex InlineCode();

    [GeneratedRegex("^([a-z][a-z0-9+.-]*:|//)", RegexOptions.IgnoreCase)]
    private static partial Regex WebAddress();

    [GeneratedRegex(@"^#{1,6}[ \t]+(?<title>[^\r\n]+?)[ \t]*#*[ \t]*\r?$", RegexOptions.Multiline)]
    private static partial Regex Heading();

    [GeneratedRegex(@"<a\s+(?:id|name)=""(?<id>[^""]+)""")]
    private static partial Regex WrittenAnchor();

    [GeneratedRegex(@"[^\p{L}\p{N}\p{M}_ -]")]
    private static partial Regex NotInSlug();
}
