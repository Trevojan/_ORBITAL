using System.Text.RegularExpressions;
using GUIDELINES_PROBE.Document;

namespace GUIDELINES_PROBE.Retired;

/// <summary>A form the guidelines stopped using, and the one that holds now.</summary>
public readonly record struct StrRetiredForm(Regex Pattern, string Current);

/// <summary>The retired forms, and the documents that may still quote them.</summary>
public static partial class StrRetired
{
    public static readonly StrRetiredForm[] Forms =
    [
        new(OldDecision(), "ADR-###"),
        new(OldPath("PLAN"), ".plan/"),
        new(OldPath("DECISIONS"), ".decisions/"),
        new(OldPath("SOURCES"), ".sources/"),
        new(OldPath("TEAM"), ".team/"),
    ];

    /// <summary>The acts and the attic: they say what was true when they were written.</summary>
    public static readonly string[] Records =
    [
        "CHANGELOG.md",
        StrDocument.Guidelines + "/.decisions/README.md",
        StrDocument.Guidelines + "/.history/",
        StrDocument.Guidelines + "/.orders/",
        StrDocument.Guidelines + "/.plan/LADDER_PLAN_M_",
    ];

    // The register before ADR-009.
    [GeneratedRegex(@"\bDC(?:\d+|#)")]
    private static partial Regex OldDecision();

    // The Classic folders before ADR-007. A dot or a word character in front makes it another name.
    private static Regex OldPath(string folder) => new($@"(?<![.\w-]){folder}/", RegexOptions.CultureInvariant);
}
