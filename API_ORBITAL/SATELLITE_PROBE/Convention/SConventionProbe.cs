namespace SATELLITE_PROBE.Convention;

/// <summary>
/// The gate on this app's shape. Each norm is probed twice: a planted breach is refused, and
/// the app as it stands has none.
/// </summary>
public sealed class SConventionProbe
{
    private static readonly DirectoryInfo App = SConvention.AppFolder();

    private static StrProject Planted(string name, params string[] references) => new(name, references, []);

    [Fact]
    public void The_gate_reads_this_app()
    {
        Assert.Contains(SConvention.ProjectsOf(App), project => project.Name == typeof(SConventionProbe).Assembly.GetName().Name);
        Assert.Contains(SConvention.SourcesOf(App).Keys, path => path.EndsWith("SConventionProbe.cs", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("PARCEL_ENGINE", "PARCEL_CORE")]
    [InlineData("PARCEL_CORE", "PARCEL_DRIVE")]
    [InlineData("PARCEL_DRIVE", "SHIPPING_PANEL")]
    [InlineData("PARCEL_DRIVE", "ROUTE_CORE")]
    [InlineData("SHIPPING_PANEL", "PARCEL_PROBE")]
    public void AR3_refuses_a_reference_that_points_outward_or_sideways(string project, string reference) =>
        Assert.Equal([$"AR3 {project} references {reference}"], SConvention.ArrowBreaches([Planted(project, reference)]));

    [Fact]
    public void AR3_the_arrow_of_this_app_points_inward() =>
        Assert.Empty(SConvention.ArrowBreaches(SConvention.ProjectsOf(App)));

    [Theory]
    [InlineData("<Project Sdk='Microsoft.NET.Sdk'><ItemGroup><ProjectReference Include='..\\ROUTE_ENGINE\\ROUTE_ENGINE.csproj' /></ItemGroup></Project>", "ROUTE_ENGINE")]
    [InlineData("<Project Sdk='Microsoft.NET.Sdk'><ItemGroup><FrameworkReference Include='Microsoft.AspNetCore.App' /></ItemGroup></Project>", "Microsoft.AspNetCore.App")]
    [InlineData("<Project Sdk='Microsoft.NET.Sdk'><ItemGroup><PackageReference Include='Photino.Blazor' Version='4.0.13' /></ItemGroup></Project>", "Photino.Blazor")]
    [InlineData("<Project Sdk='Microsoft.NET.Sdk'><PropertyGroup><UseWPF>true</UseWPF></PropertyGroup></Project>", "UseWPF")]
    [InlineData("<Project Sdk='Microsoft.NET.Sdk.Web' />", "Microsoft.NET.Sdk.Web")]
    public void AR4_refuses_an_engine_that_knows_a_project_or_a_host(string xml, string named) =>
        Assert.Equal([$"AR4 PARCEL_ENGINE references {named}"], SConvention.EngineBreaches([SConvention.Project("PARCEL_ENGINE", xml)]));

    [Fact]
    public void AR4_the_engines_of_this_app_reference_nothing() =>
        Assert.Empty(SConvention.EngineBreaches(SConvention.ProjectsOf(App)));

    [Theory]
    [InlineData]
    [InlineData("ROUTE_ENGINE")]
    [InlineData("PARCEL_ENGINE", "ROUTE_ENGINE")]
    public void AR5_refuses_a_core_with_anything_but_its_own_engine(params string[] references) =>
        Assert.Single(SConvention.CoreBreaches([Planted("PARCEL_CORE", references)]));

    [Fact]
    public void AR5_the_cores_of_this_app_reference_their_own_engine() =>
        Assert.Empty(SConvention.CoreBreaches(SConvention.ProjectsOf(App)));

    [Fact]
    public void AR8_refuses_a_second_panel() =>
        Assert.Equal(
            ["AR8 PARCEL_PANEL is a panel of SHIPPING_ORBITAL"],
            SConvention.PanelBreaches("SHIPPING_ORBITAL", [Planted("SHIPPING_PANEL"), Planted("PARCEL_PANEL")]));

    [Fact]
    public void AR8_this_app_has_no_panel_but_its_own() =>
        Assert.Empty(SConvention.PanelBreaches(App.Name, SConvention.ProjectsOf(App)));

    [Theory]
    [InlineData("public abstract class AParcel { }")]
    [InlineData("public sealed class SParcel(IClock clock) : SRoute(clock), IParcel { }")]
    [InlineData("public sealed class MParcels : List<IParcel> { }")]
    [InlineData("public sealed record RParcel(string Code) : RRoute(Code);")]
    [InlineData("@inherits CParcelList<MParcel>")]
    public void AR28_refuses_reuse_by_inheritance(string source) =>
        Assert.Single(SConvention.InheritanceBreaches("Parcel.cs", source));

    [Theory]
    [InlineData("public sealed class SParcel<T>(IClock clock) : IRule<T>, IParcel where T : class { }")]
    [InlineData("public interface IParcel : IIdentified, IWeighed { }")]
    [InlineData("public sealed class XParcelLost : Exception { }")]
    [InlineData("@inherits LayoutComponentBase")]
    [InlineData("// a class that inherits: a class SParcel : SRoute")]
    public void AR28_accepts_facets_and_the_bases_a_framework_demands(string source) =>
        Assert.Empty(SConvention.InheritanceBreaches("Parcel.cs", source));

    [Fact]
    public void AR28_no_class_of_this_app_inherits_for_reuse() =>
        Assert.Empty(SConvention.SourcesOf(App).SelectMany(file => SConvention.InheritanceBreaches(file.Key, file.Value)));

    [Theory]
    [InlineData("PARCEL_CORE/Parcel/SParcel.cs", "public sealed class ParcelHelper { }")]
    [InlineData("PARCEL_CORE/Parcel/SParcel.cs", "public sealed class ParcelDTO { }")]
    [InlineData("PARCEL_CORE/Parcel/SParcel.cs", "namespace PARCEL_CORE.Core;")]
    [InlineData("PARCEL_CORE/Common/SParcel.cs", "")]
    [InlineData("UTILS_ENGINE/Parcel/SParcel.cs", "")]
    public void AR29_refuses_a_name_that_says_no_responsibility(string path, string source) =>
        Assert.Single(SConvention.NameBreaches(path, source));

    [Fact]
    public void AR29_accepts_the_core_domain_and_words_that_only_contain_a_banned_one() =>
        Assert.Empty(SConvention.NameBreaches("PARCEL_CORE/Database/SDatabase.cs", "namespace PARCEL_CORE.Database; class SAbsence { }"));

    [Fact]
    public void AR29_every_name_of_this_app_says_a_responsibility() =>
        Assert.Empty(SConvention.SourcesOf(App).SelectMany(file => SConvention.NameBreaches(file.Key, file.Value)));

    private static Dictionary<string, string> Parcels(string service) => new()
    {
        ["PARCEL_ENGINE/Label/MLabel.cs"] = "public sealed class MLabel { }",
        ["PARCEL_ENGINE/Route/MRoute.cs"] = "public sealed class MRoute { }",
        ["PARCEL_CORE/Parcel/MParcel.cs"] =
            "public sealed class MParcel { private readonly List<MLabel> _labels; public static MParcel Along(MRoute route) => new(); }",
        ["PARCEL_CORE/Parcel/SParcel.cs"] = service,
    };

    [Theory]
    [InlineData("public sealed class SParcel { public MParcel Send(MParcel parcel, MRoute route) => parcel; }")]
    [InlineData("public sealed class SParcel { public bool Send(IReadOnlyList<MRoute> routes) => true; }")]
    [InlineData("public sealed class SParcel { public (int Days, int Cost) Quote((int Id, string Code) key, MRoute route) => (0, 0); }")]
    [InlineData("public sealed class SParcel { private static T Along<T>(T seed, MRoute route) => seed; }")]
    [InlineData("public sealed class SParcel(MRoute route) : IParcelOperations { }")]
    public void AR30_refuses_a_service_that_takes_the_model_of_another_concept(string service) =>
        Assert.Equal(["AR30 PARCEL_CORE/Parcel/SParcel.cs takes MRoute"], SConvention.SignatureBreaches(Parcels(service)));

    [Theory]
    [InlineData("public sealed class SParcel { public MParcel Send(MParcel parcel) => parcel; }")]
    [InlineData("public sealed class SParcel { public MParcel Stick(MParcel parcel, MLabel label) => parcel; }")]
    [InlineData("public sealed class SParcel { public bool Reaches(MParcel parcel, IRoute route) => true; }")]
    [InlineData("public sealed class SParcel { public MRoute Plan(IParcel parcel) => MRoute.Named(parcel.Code); }")]
    public void AR30_accepts_its_own_model_the_ones_it_holds_and_an_interface(string service) =>
        Assert.Empty(SConvention.SignatureBreaches(Parcels(service)));

    [Fact]
    public void AR30_no_service_of_this_app_takes_the_model_of_another_concept() =>
        Assert.Empty(SConvention.SignatureBreaches(SConvention.SourcesOf(App)));
}
