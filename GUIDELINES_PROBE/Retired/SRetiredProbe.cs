using GUIDELINES_PROBE.Document;

namespace GUIDELINES_PROBE.Retired;

/// <summary>The recognisers: a retired form is refused by the name of the one that replaced it.</summary>
public sealed class SRetiredProbe
{
    private const string Living = StrDocument.Guidelines + "/PROTOCOL.md";

    private static IReadOnlyList<string> UsesIn(string path, string text) =>
        SRetired.Uses(new Dictionary<string, string> { [path] = text });

    [Theory]
    [InlineData("as DC2 decided", "DC2 is now ADR-###")]
    [InlineData("the `DC#` register", "DC# is now ADR-###")]
    [InlineData("see PLAN/BACKLOG.md", "PLAN/ is now .plan/")]
    [InlineData("see `Docs/.guidelines/DECISIONS/ADR.md`", "DECISIONS/ is now .decisions/")]
    [InlineData("[briefing](../SOURCES/BRIEFING.md)", "SOURCES/ is now .sources/")]
    [InlineData("```\nTEAM/PO.md\n```", "TEAM/ is now .team/")]
    public void A_retired_form_is_refused_by_the_name_of_the_new_one(string text, string refusal) =>
        Assert.Equal([$"{Living}: {refusal}"], UsesIn(Living, text));

    [Theory]
    [InlineData("ADR-002, .plan/BACKLOG.md and .team/TEAM.md")]
    [InlineData("GRAND_PLAN/MINIMUM_PLAN")]
    public void The_current_forms_are_accepted(string text) =>
        Assert.Empty(UsesIn(Living, text));

    [Theory]
    [InlineData("CHANGELOG.md")]
    [InlineData(StrDocument.Guidelines + "/.decisions/README.md")]
    [InlineData(StrDocument.Guidelines + "/.history/README.md")]
    [InlineData(StrDocument.Guidelines + "/.orders/ORD-0001.md")]
    [InlineData(StrDocument.Guidelines + "/.plan/LADDER_PLAN_M_01.md")]
    public void A_record_keeps_the_form_it_was_written_with(string path) =>
        Assert.Empty(UsesIn(path, "DC1 lives in DECISIONS/"));

    [Fact]
    public void No_living_document_uses_a_retired_form() =>
        Assert.Empty(SRetired.Uses(SDocument.DocumentsOf(SDocument.Repository())));
}
