using GUIDELINES_PROBE.Document;

namespace GUIDELINES_PROBE.Link;

/// <summary>The link gate: planted breaches are refused, and the repository has none.</summary>
public sealed class SLinkProbe
{
    private const string Plan = StrDocument.Guidelines + "/.plan/README.md";

    private static readonly DirectoryInfo Repository = SDocument.Repository();
    private static readonly IReadOnlyDictionary<string, string> Documents = SDocument.DocumentsOf(Repository);

    /// <summary>A plan holding the given text, beside the entry point and nothing else.</summary>
    private static IReadOnlyList<string> DeadLinksOf(string text)
    {
        var documents = new Dictionary<string, string> { [StrDocument.EntryPoint] = "# Start here", [Plan] = text };

        return SLink.DeadLinks(documents, new HashSet<string>(documents.Keys) { "." });
    }

    [Fact]
    public void The_gate_reads_the_entry_point() =>
        Assert.NotEmpty(SLink.TargetsOf(StrDocument.EntryPoint, Documents[StrDocument.EntryPoint]));

    [Theory]
    [InlineData("[gone](GONE.md)")]
    [InlineData("[case](../.shortcuts/readme.md)")]
    [InlineData("[heading](../.shortcuts/README.md#gone)")]
    [InlineData("[here](#gone)")]
    [InlineData("[outside](../../../../elsewhere/README.md)")]
    [InlineData("[`code` label](GONE.md)")]
    public void A_link_that_opens_nothing_is_refused(string text) =>
        Assert.Single(DeadLinksOf(text));

    [Theory]
    [InlineData("[entry](../.shortcuts/README.md#start-here)")]
    [InlineData("[root](../../../)")]
    [InlineData("<a id=\"ar1\"></a> [norm](#ar1)")]
    [InlineData("## 1. The `F0` phase — a norm\n[phase](#1-the-f0-phase--a-norm)")]
    [InlineData("## Twice\n## Twice\n[second](#twice-1)")]
    [InlineData("[web](https://example.com/GONE.md)")]
    [InlineData("`[example](GONE.md)`")]
    [InlineData("```\n[example](GONE.md)\n```")]
    public void A_link_that_opens_or_is_only_an_example_is_accepted(string text) =>
        Assert.Empty(DeadLinksOf(text));

    [Fact]
    public void Every_internal_link_of_the_repository_opens() =>
        Assert.Empty(SLink.DeadLinks(Documents, SDocument.PathsOf(Repository)));

    [Fact]
    public void A_guideline_three_links_away_is_refused()
    {
        const string root = StrDocument.Guidelines;
        var documents = new Dictionary<string, string>
        {
            [StrDocument.EntryPoint] = "[one](../ONE.md)",
            [$"{root}/ONE.md"] = "[two](.plan/)",
            [Plan] = "[three](THREE.md)",
            [$"{root}/.plan/THREE.md"] = "",
        };

        Assert.Equal([$"{root}/.plan/THREE.md"], SLink.Unreachable(documents));
    }

    [Fact]
    public void Every_guideline_is_within_two_links_of_the_entry_point() =>
        Assert.Empty(SLink.Unreachable(Documents));
}
