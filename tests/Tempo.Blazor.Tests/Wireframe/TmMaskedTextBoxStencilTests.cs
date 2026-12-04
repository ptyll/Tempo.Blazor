using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Tempo.Blazor.Components.Wireframe;
using Tempo.Blazor.Components.Wireframe.Models;
using Xunit;

namespace Tempo.Blazor.Tests.Wireframe;

/// <summary>
/// Plan 146c7e1b phase 52. The <c>TmMaskedTextBox</c> stencil composed the shared <c>fieldBox</c> part
/// (which paints its OWN in-box text: <c>value ?? placeholder ?? label ?? "Input"</c> at x = 10) and then
/// painted the mask at the very same x/y, so the whole-pack sweep reported one stacked label pair at every
/// zoom. The mask is the in-box text of this control, so it may be painted exactly once.
/// The check works on the nested <c>&lt;g transform&gt;</c> structure (the page-level frame of a
/// stencil): every nested group keeps its own translate, and no two texts land on one absolute point.
/// </summary>
public sealed class TmMaskedTextBoxStencilTests
{
    private const string DefaultMask = "__/__/____";

    [Theory]
    [InlineData(null, null)]
    [InlineData("Birth date", null)]
    [InlineData("Birth date", "__.__.____")]
    [InlineData(null, "(___) ___-____")]
    public async Task Render_NeverStacksTwoTextsOnOnePoint(string? label, string? mask)
    {
        var svg = await RenderAsync(label, mask);

        var stacked = StackedPairs(svg);

        stacked.Should().BeEmpty("the mask is the in-box text, so the fieldBox text may not be painted under it");
    }

    [Fact]
    public async Task Render_PaintsTheMaskOnceAndTheLabelOnce()
    {
        var svg = await RenderAsync("Birth date", "__.__.____");

        Texts(svg).Select(t => t.Text).Should().Equal("Birth date", "__.__.____");
    }

    [Fact]
    public async Task Render_WithoutAMask_PaintsTheDefaultMask()
    {
        var svg = await RenderAsync(null, null);

        Texts(svg).Select(t => t.Text).Should().Equal(DefaultMask);
    }

    [Fact]
    public async Task Render_DrawsTheLabelTheBoxAndTheMask_InNonEmptyTransformedGroups()
    {
        var svg = await RenderAsync("Birth date", "__.__.____");
        var root = XElement.Parse("<root>" + svg + "</root>");

        var groups = root.Descendants().Where(e => e.Name.LocalName == "g" && e.Attribute("transform") is not null).ToList();

        groups.Should().OnlyContain(g => g.Nodes().Any(), "an empty g[transform] is the collapsed-renderer defect");
        root.Descendants().Count(e => e.Name.LocalName == "rect").Should().Be(1, "one field box");
        root.Descendants().Count(e => e.Name.LocalName == "text").Should().Be(2, "the label and the mask, nothing else");
    }

    [Fact]
    public async Task Disabled_DimsOnce_AndPaintsTheMutedBox()
    {
        var svg = await RenderAsync("Birth date", "__.__.____", ("disabled", true));

        Regex.Matches(svg, "opacity=\"0.45\"").Count.Should().Be(1, "label, box and mask share ONE dim, they must not multiply");
        var rect = XElement.Parse("<root>" + svg + "</root>").Descendants().Single(e => e.Name.LocalName == "rect");
        rect.Attribute("fill")!.Value.Should().Be(TokenFill("color.surface.muted"),
            "a disabled field paints the muted surface, exactly like the shared field box");
    }

    [Fact]
    public async Task Enabled_PaintsTheSurfaceBox_AndNoDim()
    {
        var svg = await RenderAsync("Birth date", "__.__.____");

        svg.Should().NotContain("opacity=\"0.45\"");
        var rect = XElement.Parse("<root>" + svg + "</root>").Descendants().Single(e => e.Name.LocalName == "rect");
        rect.Attribute("fill")!.Value.Should().Be(TokenFill("color.surface"));
    }

    [Fact]
    public async Task Required_MarksTheLabelWithAnAsterisk()
    {
        var svg = await RenderAsync("Birth date", "__.__.____", ("required", true));

        Texts(svg).Select(t => t.Text).Should().Equal("Birth date *", "__.__.____");
    }

    /// <summary>The literal the built-in pack's light theme resolves the token to (tempo.stencil.json "tokens").</summary>
    private static string TokenFill(string token) => token switch
    {
        "color.surface" => "#ffffff",
        "color.surface.muted" => "#f3f4f6",
        _ => throw new ArgumentOutOfRangeException(nameof(token), token, null)
    };

    private sealed record TextAt(string Text, double X, double Y);

    private static List<TextAt> Texts(string svg)
    {
        var root = XElement.Parse("<root>" + svg + "</root>");
        var result = new List<TextAt>();
        foreach (var text in root.Descendants().Where(e => e.Name.LocalName == "text"))
        {
            var content = text.Value.Trim();
            if (content.Length == 0)
                continue;

            double x = Number(text.Attribute("x")), y = Number(text.Attribute("y"));
            foreach (var group in text.Ancestors().Where(a => a.Name.LocalName == "g"))
            {
                var (tx, ty) = Translate(group.Attribute("transform")?.Value);
                x += tx;
                y += ty;
            }

            result.Add(new TextAt(content, Math.Round(x, 1), Math.Round(y, 1)));
        }

        return result;
    }

    private static List<string> StackedPairs(string svg)
    {
        var texts = Texts(svg);
        var pairs = new List<string>();
        for (var i = 0; i < texts.Count; i++)
            for (var j = i + 1; j < texts.Count; j++)
                if (Math.Abs(texts[i].X - texts[j].X) < 0.5 && Math.Abs(texts[i].Y - texts[j].Y) < 0.5)
                    pairs.Add($"'{texts[i].Text}' and '{texts[j].Text}' at {texts[i].X},{texts[i].Y}");
        return pairs;
    }

    private static double Number(XAttribute? attribute)
        => attribute is not null && double.TryParse(attribute.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? value
            : 0;

    private static (double X, double Y) Translate(string? transform)
    {
        if (string.IsNullOrEmpty(transform))
            return (0, 0);
        var match = System.Text.RegularExpressions.Regex.Match(
            transform, @"translate\(\s*(-?[\d.]+)[ ,]+(-?[\d.]+)\s*\)");
        return match.Success
            ? (double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture), double.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture))
            : (0, 0);
    }

    private static async Task<string> RenderAsync(string? label, string? mask, params (string Key, object? Value)[] extra)
    {
        var def = new BuiltInStencilPackProvider().GetDefinitions()
            .Single(definition => definition.Type == "TmMaskedTextBox");
        var element = new WireframeElement { Id = "sut", Type = "TmMaskedTextBox", W = def.DefaultWidth, H = def.DefaultHeight };
        if (label is not null)
            element.SetProp("label", label);
        if (mask is not null)
            element.SetProp("mask", mask);
        foreach (var (key, value) in extra)
            element.SetProp(key, value);

        var services = new ServiceCollection();
        services.AddLogging();
        await using var htmlRenderer = new HtmlRenderer(services.BuildServiceProvider(), NullLoggerFactory.Instance);
        return await htmlRenderer.Dispatcher.InvokeAsync(async () =>
        {
            var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                ["Content"] = (RenderFragment)(builder => def.RenderSvg(element, builder))
            });
            var output = await htmlRenderer.RenderComponentAsync<FragmentHost>(parameters);
            return output.ToHtmlString();
        });
    }

    private sealed class FragmentHost : ComponentBase
    {
        [Parameter] public RenderFragment? Content { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, Content);
    }
}
