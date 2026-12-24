namespace GUIDELINES_PROBE.Retired;

/// <summary>Names every retired form a living document still uses, and the form that replaced it.</summary>
public static class SRetired
{
    public static IReadOnlyList<string> Uses(IReadOnlyDictionary<string, string> documents) =>
    [
        .. from document in documents
           where !IsRecord(document.Key)
           from form in StrRetired.Forms
           from use in form.Pattern.Matches(document.Value).Select(match => match.Value).Distinct()
           select $"{document.Key}: {use} is now {form.Current}",
    ];

    private static bool IsRecord(string path) =>
        StrRetired.Records.Any(record => path.StartsWith(record, StringComparison.Ordinal));
}
