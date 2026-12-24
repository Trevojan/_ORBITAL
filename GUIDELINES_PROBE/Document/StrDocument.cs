namespace GUIDELINES_PROBE.Document;

/// <summary>Where the repository's published documents are.</summary>
public static class StrDocument
{
    public const string SolutionFile = "_ORBITAL.slnx";
    public const string Guidelines = "Docs/.guidelines";
    public const string EntryPoint = Guidelines + "/.shortcuts/README.md";
    public const string Index = "README.md";

    /// <summary>The published documents outside the guidelines. A root AGENTS.md is local (ADR-011).</summary>
    public static readonly string[] RootDocuments = ["README.md", "CLAUDE.md", "CHANGELOG.md"];

    /// <summary>Folders that are never published, or that a tool writes.</summary>
    public static readonly string[] UnpublishedFolders = [".git", ".scope", ".vs", "bin", "obj", "node_modules"];
}
