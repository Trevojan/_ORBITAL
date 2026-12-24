using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace SATELLITE_PROBE.Convention;

/// <summary>
/// Reads an app's project files and sources, and names every breach of the invariants a
/// machine can check: AR3, AR4, AR5, AR8, AR28, AR29 and AR30. Every app carries its own
/// copy, because every app is independently deletable.
/// </summary>
public static partial class SConvention
{
    /// <summary>The nearest folder above the running probe that is an app.</summary>
    public static DirectoryInfo AppFolder()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);

        while (!folder.Name.EndsWith(StrConvention.AppSuffix, StringComparison.Ordinal))
        {
            folder = folder.Parent ?? throw new DirectoryNotFoundException("The probe does not run inside an app.");
        }

        return folder;
    }

    public static IReadOnlyList<StrProject> ProjectsOf(DirectoryInfo app) =>
        [.. FilesOf(app, ".csproj").Select(file => Project(Path.GetFileNameWithoutExtension(file), File.ReadAllText(file)))];

    /// <summary>Every C# and Razor file of the app, by its path inside it.</summary>
    public static IReadOnlyDictionary<string, string> SourcesOf(DirectoryInfo app) =>
        FilesOf(app, ".cs", ".razor").ToDictionary(file => Path.GetRelativePath(app.FullName, file), File.ReadAllText);

    public static StrProject Project(string name, string xml)
    {
        var root = XDocument.Parse(xml).Root!;
        var sdk = (string?)root.Attribute("Sdk") ?? "";

        IEnumerable<string> Included(string item) =>
            root.Descendants(item).Select(element => (string?)element.Attribute("Include") ?? "");

        var references = Included("ProjectReference").Select(path => path.Split('\\', '/')[^1].Replace(".csproj", ""));

        IEnumerable<string> hosts =
        [
            .. new[] { sdk }.Where(value => value != StrConvention.PlainSdk),
            .. Included("FrameworkReference"),
            .. Included("PackageReference").Where(IsHostPackage),
            .. root.Descendants().Where(IsHostSwitch).Select(element => element.Name.LocalName),
        ];

        return new StrProject(name, [.. references], [.. hosts]);
    }

    /// <summary>AR3: a project references inward only, and a _DRIVE no concept but its own.</summary>
    public static IReadOnlyList<string> ArrowBreaches(IEnumerable<StrProject> projects) =>
    [
        .. from project in projects
           from reference in project.References
           where !PointsInward(project, reference)
           select $"AR3 {project.Name} references {reference}",
    ];

    /// <summary>AR4: an _ENGINE references no project and no host framework.</summary>
    public static IReadOnlyList<string> EngineBreaches(IEnumerable<StrProject> projects) =>
    [
        .. from project in projects
           where project.Domain == "ENGINE"
           from reference in project.References.Concat(project.Hosts)
           select $"AR4 {project.Name} references {reference}",
    ];

    /// <summary>AR5: a _CORE references its own _ENGINE, and nothing else.</summary>
    public static IReadOnlyList<string> CoreBreaches(IEnumerable<StrProject> projects) =>
    [
        .. from project in projects
           where project.Domain == "CORE"
           where !project.References.SequenceEqual([$"{project.Concept}_ENGINE"])
           select $"AR5 {project.Name} references [{string.Join(", ", project.References)}]",
    ];

    /// <summary>AR8: at most one _PANEL, named after the app.</summary>
    public static IReadOnlyList<string> PanelBreaches(string app, IEnumerable<StrProject> projects)
    {
        var expected = app[..^StrConvention.AppSuffix.Length] + "_PANEL";

        return
        [
            .. from project in projects
               where project.Domain == "PANEL" && project.Name != expected
               select $"AR8 {project.Name} is a panel of {app}",
        ];
    }

    /// <summary>AR28: no abstract class, and no base class but the ones a framework demands.</summary>
    public static IReadOnlyList<string> InheritanceBreaches(string path, string source)
    {
        var code = CodeOf(source);

        return
        [
            .. from Match type in TypeDeclaration().Matches(code)
               where IsClass(type) && type.Groups["modifiers"].Value.Contains("abstract")
               select $"AR28 {path}: {type.Groups["name"].Value} is abstract",
            .. from Match type in TypeDeclaration().Matches(code)
               where IsClass(type)
               from parent in ParentsOf(type.Groups["rest"].Value)
               where IsRefusedParent(parent)
               select $"AR28 {path}: {type.Groups["name"].Value} inherits {parent}",
            .. from Match inherits in RazorInherits().Matches(code)
               let parent = SimpleName(inherits.Groups["name"].Value)
               where IsRefusedParent(parent)
               select $"AR28 {path}: the component inherits {parent}",
        ];
    }

    /// <summary>AR29: no type, namespace, folder or project carries a banned name.</summary>
    public static IReadOnlyList<string> NameBreaches(string path, string source)
    {
        var code = CodeOf(source);

        var names = TypeDeclaration().Matches(code).Select(type => type.Groups["name"].Value)
            .Concat(NamespaceDeclaration().Matches(code).SelectMany(space => space.Groups["name"].Value.Split('.')))
            .Concat(path.Split('\\', '/').Select(Path.GetFileNameWithoutExtension).OfType<string>());

        return [.. names.Distinct().Where(IsBanned).Select(name => $"AR29 {path}: {name}")];
    }

    /// <summary>
    /// AR30: a service takes its own concept's model, or one its own model holds. Any other
    /// concept's model reaches it through an interface.
    /// </summary>
    public static IReadOnlyList<string> SignatureBreaches(IReadOnlyDictionary<string, string> sources)
    {
        var models = sources
            .Where(file => ModelFile().IsMatch(FileOf(file.Key)))
            .ToLookup(file => ConceptOf(file.Key), file => CodeOf(file.Value));

        return
        [
            .. from file in sources
               where ServiceFile().IsMatch(FileOf(file.Key)) && !IsProbe(file.Key)
               let allowed = models[ConceptOf(file.Key)].SelectMany(ModelsWithin).ToHashSet()
               from taken in ModelsTakenBy(CodeOf(file.Value)).Distinct()
               where !allowed.Contains(taken)
               select $"AR30 {file.Key} takes {taken}",
        ];
    }

    private static IEnumerable<string> FilesOf(DirectoryInfo app, params string[] extensions) =>
        Directory.EnumerateFiles(app.FullName, "*", SearchOption.AllDirectories)
            .Where(file => extensions.Contains(Path.GetExtension(file)))
            .Where(file => !Path.GetRelativePath(app.FullName, file).Split(Path.DirectorySeparatorChar)
                .Intersect(StrConvention.GeneratedFolders).Any());

    // _PANEL is the composition root and _PROBE sits outside the arrow: both reference what
    // they need, and nothing references them.
    private static bool PointsInward(StrProject project, string reference)
    {
        var target = new StrProject(reference, [], []);

        return target.Domain is not ("PANEL" or "PROBE") && project.Domain switch
        {
            "PANEL" or "PROBE" => true,
            "DRIVE" => target.Domain == "CORE" && target.Concept == project.Concept,
            "CORE" => target.Domain == "ENGINE",
            _ => false,
        };
    }

    private static bool IsHostPackage(string package) =>
        StrConvention.HostPackages.Any(host => package.StartsWith(host, StringComparison.OrdinalIgnoreCase));

    private static bool IsHostSwitch(XElement element) =>
        StrConvention.HostSwitches.Contains(element.Name.LocalName)
        && element.Value.Trim().Equals("true", StringComparison.OrdinalIgnoreCase);

    private static bool IsClass(Match type) =>
        type.Groups["kind"].Value is "class" or "record" or "record class";

    private static bool IsRefusedParent(string parent) =>
        !InterfaceName().IsMatch(parent) && !StrConvention.FrameworkBases.Contains(parent);

    private static bool IsBanned(string name) =>
        name.Equals(StrConvention.BannedWhole, StringComparison.Ordinal)
        || NameWord().Matches(name).Any(word =>
            StrConvention.BannedWords.Contains(word.Value, StringComparer.OrdinalIgnoreCase));

    // A concept is a folder (AR10), whichever project of the app the file is in.
    private static string ConceptOf(string path) => path.Split('\\', '/') is [.., var folder, _] ? folder : "";

    private static string FileOf(string path) => path.Split('\\', '/')[^1];

    private static bool IsProbe(string path) => path.Split('\\', '/')[0].EndsWith("_PROBE", StringComparison.Ordinal);

    /// <summary>The models a model file declares, and the ones they hold as state.</summary>
    private static IEnumerable<string> ModelsWithin(string code)
    {
        var types = TypeDeclaration().Matches(code);

        return types.Select(type => type.Groups["name"].Value)
            .Concat(types.Where(IsRecord).SelectMany(type => ModelsIn(type.Groups["rest"].Value)))
            .Concat(HeldState().Matches(code).SelectMany(state => ModelsIn(state.Groups["type"].Value)));
    }

    /// <summary>The models among the parameters of every method and constructor.</summary>
    private static IEnumerable<string> ModelsTakenBy(string code) =>
        TypeDeclaration().Matches(code).Select(type => type.Groups["rest"].Value)
            .Concat(Signature().Matches(code).Select(method => method.Groups["parameters"].Value))
            .SelectMany(ModelsIn);

    private static IEnumerable<string> ModelsIn(string text) => ModelName().Matches(text).Select(model => model.Value);

    private static bool IsRecord(Match type) => type.Groups["kind"].Value.StartsWith("record", StringComparison.Ordinal);

    /// <summary>The base list of a declaration, without type arguments, parameters or constraints.</summary>
    private static IEnumerable<string> ParentsOf(string rest)
    {
        var head = Unnested(rest).Split(" where ")[0];
        var colon = head.IndexOf(':');

        return colon < 0 ? [] : head[(colon + 1)..].Split(',').Select(SimpleName);
    }

    private static string SimpleName(string name) => Unnested(name).Trim().Split('.')[^1];

    /// <summary>The text on one line, with every bracketed group removed from the inside out.</summary>
    private static string Unnested(string text)
    {
        var flat = Whitespace().Replace(text, " ");

        while (Bracketed().IsMatch(flat))
        {
            flat = Bracketed().Replace(flat, "");
        }

        return flat;
    }

    /// <summary>The source without its comments and literals, so prose is never read as code.</summary>
    private static string CodeOf(string source) => CommentOrLiteral().Replace(source, " ");

    [GeneratedRegex("\"\"\"[\\s\\S]*?\"\"\"|@\"(?:[^\"]|\"\")*\"|\"(?:\\\\.|[^\"\\\\\\n])*\"|'(?:\\\\.|[^'\\\\\\n])'|@\\*[\\s\\S]*?\\*@|/\\*[\\s\\S]*?\\*/|//[^\\n]*")]
    private static partial Regex CommentOrLiteral();

    // The lookbehind leaves out a constraint, "where T : class".
    [GeneratedRegex(@"(?<modifiers>(?:\b(?:public|internal|private|protected|sealed|abstract|static|partial|readonly|file|ref|new|unsafe)\s+)*)(?<![:,]\s*)\b(?<kind>record\s+struct|record\s+class|record|class|struct|interface|enum)\s+(?<name>[A-Za-z_]\w*)(?<rest>[^{;]*)")]
    private static partial Regex TypeDeclaration();

    [GeneratedRegex(@"\bnamespace\s+(?<name>[\w.]+)")]
    private static partial Regex NamespaceDeclaration();

    [GeneratedRegex(@"^\s*@inherits\s+(?<name>[^\r\n]+)", RegexOptions.Multiline)]
    private static partial Regex RazorInherits();

    [GeneratedRegex("^I[A-Z]")]
    private static partial Regex InterfaceName();

    [GeneratedRegex("^S[A-Z].*\\.cs$")]
    private static partial Regex ServiceFile();

    [GeneratedRegex("^M[A-Z].*\\.cs$")]
    private static partial Regex ModelFile();

    [GeneratedRegex(@"\bM[A-Z]\w*")]
    private static partial Regex ModelName();

    // An instance field or an auto-property; an expression body computes, so it holds nothing.
    [GeneratedRegex(@"\b(?:public|internal|private|protected)\s+(?!static\b)(?:(?:readonly|required)\s+)*(?<type>[^;={}()]+?)\s+\w+\s*(?:;|=(?!>)|\{\s*get\s*;)")]
    private static partial Regex HeldState();

    // A return type may be a tuple, and a parameter may carry one nested pair of parentheses.
    [GeneratedRegex(@"\b(?:public|internal|private|protected)\s(?:\([^()]*\)|[^;={}()])*?\b\w+\s*(?:<[^<>()]*>)?\s*\((?<parameters>(?:[^()]|\([^()]*\))*)\)")]
    private static partial Regex Signature();

    [GeneratedRegex("[A-Z]+(?![a-z])|[A-Z]?[a-z]+")]
    private static partial Regex NameWord();

    [GeneratedRegex(@"<[^<>]*>|\([^()]*\)|\[[^\[\]]*\]")]
    private static partial Regex Bracketed();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
