namespace SATELLITE_PROBE.Convention;

/// <summary>What the convention gate compares an app against.</summary>
public static class StrConvention
{
    public const string AppSuffix = "_ORBITAL";
    public const string PlainSdk = "Microsoft.NET.Sdk";

    /// <summary>Packages that bring a host with them, by the start of their name (AR4).</summary>
    public static readonly string[] HostPackages =
    [
        "Microsoft.AspNetCore", "Microsoft.Extensions.Hosting", "Microsoft.Maui",
        "Microsoft.WindowsAppSDK", "Photino", "Avalonia",
    ];

    /// <summary>MSBuild switches that bring a desktop host with them (AR4).</summary>
    public static readonly string[] HostSwitches = ["UseWPF", "UseWindowsForms", "UseMaui"];

    /// <summary>The base classes a framework demands: a Razor component's and an exception's (AR28).</summary>
    public static readonly string[] FrameworkBases = ["ComponentBase", "LayoutComponentBase", "Exception"];

    /// <summary>Refused as any word of a name (AR29).</summary>
    public static readonly string[] BannedWords =
        ["Base", "Abs", "Mgr", "Helper", "Helpers", "Common", "Utils", "Dto"];

    /// <summary>Refused only as the whole name: the _CORE suffix is a domain (AR29).</summary>
    public const string BannedWhole = "Core";

    /// <summary>Folders that hold what a build or a package manager wrote.</summary>
    public static readonly string[] GeneratedFolders = ["bin", "obj", "node_modules"];
}

/// <summary>A project as its .csproj declares it.</summary>
public readonly record struct StrProject(string Name, IReadOnlyList<string> References, IReadOnlyList<string> Hosts)
{
    public string Concept => Name[..Math.Max(0, Name.LastIndexOf('_'))];

    public string Domain => Name[(Name.LastIndexOf('_') + 1)..];
}
