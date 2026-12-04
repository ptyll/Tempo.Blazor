using System.Globalization;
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
/// Plan 146c7e1b phase 52 review. The shared <c>fieldBox</c> part is split into a <c>fieldFrame</c> (label +
/// box) and its in-box text so a stencil with a different in-box text (<c>TmMaskedTextBox</c>) composes the
/// frame instead of copying it. The split may add a nested group but must not move a single primitive: every
/// stencil that renders <c>fieldBox</c> keeps its absolute geometry, colours and dim, which this test pins
/// by flattening the SVG (absolute position, effective opacity) against a recorded golden.
/// </summary>
public sealed class FieldBoxPartRenderTests
{
    public static TheoryData<string, string> Cases => new()
    {
        { "plain", "TmTextInput|label=Customer;placeholder=Enter name" },
        { "no-label", "TmTextInput|placeholder=Enter name" },
        { "value", "TmTextInput|label=Customer;value=Alice" },
        { "required", "TmTextInput|label=Customer;required=true" },
        { "disabled", "TmTextInput|label=Customer;placeholder=Enter name;disabled=true" },
        { "select", "TmSelect|label=Country;placeholder=Choose" },
        { "currency", "TmCurrencyInput|label=Total;currencySymbol=$" },
        { "decimal-disabled", "TmDecimalInput|label=Rate;disabled=true;percent=true" },
        { "expression", "TmExpressionEditor|label=Rule;placeholder=amount" },
        { "multicolumn", "TmMultiColumnComboBox|label=Account;placeholder=Pick" },
        { "multiselect", "TmMultiSelect|label=Roles;placeholder=Pick roles" },
        { "number", "TmNumberInput|label=Quantity" },
        { "masked", "TmMaskedTextBox|label=Birth;mask=__.__.____" },
        { "masked-disabled", "TmMaskedTextBox|label=Birth;mask=__.__.____;disabled=true" },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task FieldBoxStencils_KeepTheirFlattenedGeometry(string name, string spec)
    {
        var flat = await FlattenAsync(spec);

        Golden.Should().ContainKey(name, "every case has a recorded golden");
        flat.Should().Equal(Golden[name]);
    }

    private static readonly Dictionary<string, string[]> Golden = new()
    {
        ["masked-disabled"] =
        [
            "text[x=0,y=10,font-size=10,fill=#6b7280,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*0.45:Birth",
            "rect[x=0,y=20,width=180,height=16,rx=6,fill=#f3f4f6,stroke=#e5e7eb,stroke-width=1]*0.45:",
            "text[x=10,y=28,font-size=10,fill=#9ca3af,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*0.45:__.__.____"
        ],
        ["masked"] =
        [
            "text[x=0,y=10,font-size=10,fill=#6b7280,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*1:Birth",
            "rect[x=0,y=20,width=180,height=16,rx=6,fill=#ffffff,stroke=#e5e7eb,stroke-width=1]*1:",
            "text[x=10,y=28,font-size=10,fill=#9ca3af,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*1:__.__.____"
        ],
        ["multicolumn"] =
        [
            "text[x=0,y=10,font-size=10,fill=#6b7280,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*1:Account",
            "rect[x=0,y=20,width=200,height=16,rx=6,fill=#ffffff,stroke=#e5e7eb,stroke-width=1]*1:",
            "text[x=10,y=28,font-size=10,fill=#9ca3af,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*1:Pick",
            "line[x1=174,y1=4,x2=174,y2=32,stroke=#e5e7eb,stroke-width=1]*1:",
            "line[x1=180,y1=25,x2=184,y2=30,stroke=#6b7280,stroke-width=1]*1:",
            "line[x1=188,y1=25,x2=184,y2=30,stroke=#6b7280,stroke-width=1]*1:"
        ],
        ["plain"] =
        [
            "text[x=0,y=10,font-size=10,fill=#6b7280,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*1:Customer",
            "rect[x=0,y=20,width=240,height=36,rx=6,fill=#ffffff,stroke=#e5e7eb,stroke-width=1]*1:",
            "text[x=10,y=38,font-size=10,fill=#9ca3af,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*1:Enter name"
        ],
        ["disabled"] =
        [
            "text[x=0,y=10,font-size=10,fill=#6b7280,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*0.45:Customer",
            "rect[x=0,y=20,width=240,height=36,rx=6,fill=#f3f4f6,stroke=#e5e7eb,stroke-width=1]*0.45:",
            "text[x=10,y=38,font-size=10,fill=#9ca3af,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*0.45:Enter name"
        ],
        ["number"] =
        [
            "text[x=0,y=10,font-size=10,fill=#6b7280,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*1:Quantity",
            "rect[x=0,y=20,width=200,height=36,rx=6,fill=#ffffff,stroke=#e5e7eb,stroke-width=1]*1:",
            "text[x=10,y=38,font-size=10,fill=#9ca3af,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*1:Quantity"
        ],
        ["decimal-disabled"] =
        [
            "text[x=0,y=10,font-size=10,fill=#6b7280,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*0.2025:Rate",
            "rect[x=0,y=20,width=200,height=36,rx=6,fill=#f3f4f6,stroke=#e5e7eb,stroke-width=1]*0.2025:",
            "text[x=10,y=38,font-size=10,fill=#9ca3af,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*0.2025:Rate",
            "text[x=182,y=38,font-size=11,fill=#6b7280,text-anchor=middle,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*0.45:%"
        ],
        ["currency"] =
        [
            "text[x=0,y=10,font-size=10,fill=#6b7280,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*1:Total",
            "rect[x=0,y=20,width=200,height=36,rx=6,fill=#ffffff,stroke=#e5e7eb,stroke-width=1]*1:",
            "text[x=10,y=38,font-size=10,fill=#9ca3af,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*1:Total",
            "text[x=182,y=38,font-size=11,fill=#6b7280,text-anchor=middle,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*1:$"
        ],
        ["multiselect"] =
        [
            "text[x=0,y=10,font-size=10,fill=#6b7280,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*1:Roles",
            "rect[x=0,y=20,width=240,height=36,rx=6,fill=#ffffff,stroke=#e5e7eb,stroke-width=1]*1:",
            "text[x=10,y=38,font-size=10,fill=#9ca3af,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*1:Pick roles",
            "rect[x=8,y=28,width=54,height=20,rx=10,fill=#dbeafe,stroke=#93c5fd,stroke-width=1]*1:",
            "text[x=18,y=38,font-size=9,fill=#3b82f6,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*1:Item",
            "text[x=72,y=38,font-size=9,fill=#6b7280,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*1:+2",
            "line[x1=220,y1=35,x2=224,y2=40,stroke=#6b7280,stroke-width=1]*1:",
            "line[x1=228,y1=35,x2=224,y2=40,stroke=#6b7280,stroke-width=1]*1:"
        ],
        ["expression"] =
        [
            "text[x=0,y=10,font-size=10,fill=#6b7280,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*1:Rule",
            "rect[x=0,y=20,width=280,height=36,rx=6,fill=#ffffff,stroke=#e5e7eb,stroke-width=1]*1:",
            "text[x=10,y=38,font-size=10,fill=#9ca3af,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*1:amount",
            "text[x=260,y=38,font-size=11,fill=#6b7280,text-anchor=middle,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*1:{}"
        ],
        ["value"] =
        [
            "text[x=0,y=10,font-size=10,fill=#6b7280,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*1:Customer",
            "rect[x=0,y=20,width=240,height=36,rx=6,fill=#ffffff,stroke=#e5e7eb,stroke-width=1]*1:",
            "text[x=10,y=38,font-size=10,fill=#111827,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*1:Alice"
        ],
        ["select"] =
        [
            "text[x=0,y=10,font-size=10,fill=#6b7280,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*1:Country",
            "rect[x=0,y=20,width=200,height=36,rx=6,fill=#ffffff,stroke=#e5e7eb,stroke-width=1]*1:",
            "text[x=10,y=38,font-size=10,fill=#9ca3af,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*1:Choose",
            "line[x1=180,y1=35,x2=184,y2=40,stroke=#6b7280,stroke-width=1]*1:",
            "line[x1=188,y1=35,x2=184,y2=40,stroke=#6b7280,stroke-width=1]*1:"
        ],
        ["no-label"] =
        [
            "rect[x=0,y=0,width=240,height=56,rx=6,fill=#ffffff,stroke=#e5e7eb,stroke-width=1]*1:",
            "text[x=10,y=28,font-size=10,fill=#9ca3af,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*1:Enter name"
        ],
        ["required"] =
        [
            "text[x=0,y=10,font-size=10,fill=#6b7280,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*1:Customer *",
            "rect[x=0,y=20,width=240,height=36,rx=6,fill=#ffffff,stroke=#e5e7eb,stroke-width=1]*1:",
            "text[x=10,y=38,font-size=10,fill=#9ca3af,text-anchor=start,dominant-baseline=middle,font-family=ui-sans-serif,system-ui,font-weight=normal]*1:Customer"
        ],
    };

    private static async Task<string[]> FlattenAsync(string spec)
    {
        var parts = spec.Split('|');
        var def = new BuiltInStencilPackProvider().GetDefinitions().Single(d => d.Type == parts[0]);
        var element = new WireframeElement { Id = "sut", Type = parts[0], W = def.DefaultWidth, H = def.DefaultHeight };
        foreach (var pair in parts[1].Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = pair.Split('=');
            element.SetProp(kv[0], kv[1] is "true" ? true : kv[1]);
        }

        var services = new ServiceCollection();
        services.AddLogging();
        await using var htmlRenderer = new HtmlRenderer(services.BuildServiceProvider(), NullLoggerFactory.Instance);
        var svg = await htmlRenderer.Dispatcher.InvokeAsync(async () =>
        {
            var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                ["Content"] = (RenderFragment)(builder => def.RenderSvg(element, builder))
            });
            var output = await htmlRenderer.RenderComponentAsync<FragmentHost>(parameters);
            return output.ToHtmlString();
        });

        var root = XElement.Parse("<root>" + svg + "</root>");
        var lines = new List<string>();
        foreach (var e in root.Descendants().Where(e => e.Name.LocalName is "text" or "rect" or "line" or "circle" or "path"))
        {
            double x = 0, y = 0, opacity = 1;
            foreach (var g in e.Ancestors().Where(a => a.Name.LocalName == "g"))
            {
                var t = System.Text.RegularExpressions.Regex.Match(
                    g.Attribute("transform")?.Value ?? "", @"translate\(\s*(-?[\d.]+)[ ,]+(-?[\d.]+)\s*\)");
                if (t.Success)
                {
                    x += double.Parse(t.Groups[1].Value, CultureInfo.InvariantCulture);
                    y += double.Parse(t.Groups[2].Value, CultureInfo.InvariantCulture);
                }

                if (double.TryParse(g.Attribute("opacity")?.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var o))
                    opacity *= o;
            }

            var attrs = string.Join(",", e.Attributes()
                .Where(a => a.Name.LocalName != "id")
                .Select(a => a.Name.LocalName is "x" or "y" && double.TryParse(a.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var v)
                    ? $"{a.Name.LocalName}={(a.Name.LocalName == "x" ? x + v : y + v).ToString("0.##", CultureInfo.InvariantCulture)}"
                    : $"{a.Name.LocalName}={a.Value}"));
            lines.Add($"{e.Name.LocalName}[{attrs}]*{opacity.ToString("0.####", CultureInfo.InvariantCulture)}:{e.Value.Trim()}");
        }

        return lines.ToArray();
    }

    private sealed class FragmentHost : ComponentBase
    {
        [Parameter] public RenderFragment? Content { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, Content);
    }
}
