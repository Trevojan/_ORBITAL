using Bunit;
using BEACON_CORE;
using BEACON_CORE.Readout;
using BEACON_ENGINE.Viewport;
using Microsoft.Extensions.DependencyInjection;

namespace BEACON_PROBE.Markup;

/// <summary>
/// Probes the page's markup with bUnit: the component is rendered with no browser, and the
/// layout the engine decided must reach the DOM unchanged.
/// </summary>
public sealed class SAppMarkupProbe : IDisposable
{
    private readonly BunitContext _context = new();

    public SAppMarkupProbe()
    {
        _context.Services.AddSingleton<IViewportOperations, SViewport>();
        _context.Services.AddSingleton<IReadoutOperations, SReadout>();
        _context.Services.AddSingleton<IReadoutSource>(new StrFixedSource(MReadout.Empty));
    }

    public void Dispose() => _context.Dispose();

    // 320, 664 and 1008 px hold one, two and three columns of 320 px (SViewportProbe).
    [Theory]
    [InlineData(StrViewport.MinUsableWidthPx, 1)]
    [InlineData(664, 2)]
    [InlineData(1008, 3)]
    public void The_page_is_as_wide_as_the_columns_that_fit(int widthPx, int columns)
    {
        var page = _context.Render<App>(parameters => parameters.Add(app => app.WidthPx, widthPx));

        Assert.Equal($"max-width: {columns * 320}px", page.Find(".beacon").GetAttribute("style"));
        Assert.Contains($"{columns} column(s)", page.Find(".muted").TextContent);
    }

    [Fact]
    public void An_empty_source_leaves_the_refresh_button_enabled()
    {
        var page = _context.Render<App>();

        Assert.False(page.Find("button").HasAttribute("disabled"));
        Assert.Contains("Refresh from API", page.Find("button").TextContent);
    }

    /// <summary>A source that always answers with the same reading.</summary>
    private sealed record StrFixedSource(MReadout Reading) : IReadoutSource
    {
        public Task<MReadout> LatestAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(Reading);
    }
}
