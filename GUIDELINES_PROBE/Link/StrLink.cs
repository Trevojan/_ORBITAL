namespace GUIDELINES_PROBE.Link;

/// <summary>What the link gate allows.</summary>
public static class StrLink
{
    /// <summary>How many links may separate the entry point from a guideline.</summary>
    public const int MaxDistance = 2;
}

/// <summary>A link as a document writes it: the path as resolved from the root, and the anchor.</summary>
public readonly record struct StrTarget(string Written, string Path, string Anchor);
