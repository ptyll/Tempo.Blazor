using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Tempo.Blazor.Components.Wireframe;
using Tempo.Blazor.Components.Wireframe.Models;
using Xunit;

namespace Tempo.Blazor.Tests.Wireframe;

/// <summary>
/// Redesign plan 146c7e1b, phase 8: the <c>TmDocumentEditor</c> stencil has a phone variant - a frame narrower than the stencil's default width paints the
/// compact header, the Home / Insert / Review / View tabs, one tools row and the action bar (Comments, Print, the primary Save, More) - and keeps the
/// ribbon-and-page picture at its default size. The role stays <c>rich-text-editor</c>.
/// </summary>
public sealed class DocumentEditorPhoneStencilTests
{
    [Fact]
    public async Task NarrowFrame_PaintsThePhoneVariant_WithTheActionBar()
    {
        var phone = await RenderAsync(360, 640);

        phone.Should().Contain("Comments").And.Contain("Save").And.Contain("More");
        phone.Should().Contain("Review").And.Contain("View");
        phone.Should().NotContain("Structure", "a phone has no navigation column");
    }

    [Fact]
    public async Task DefaultSizedFrame_KeepsTheDesktopVariant()
    {
        var desktop = await RenderAsync(480, 360);

        desktop.Should().NotContain("Comments");
        desktop.Should().Contain(">B<");
    }

    [Fact]
    public void TheStencilKeepsItsRole()
    {
        var def = new BuiltInStencilPackProvider().GetDefinitions().Single(d => d.Type == "TmDocumentEditor");

        def.Roles.Should().BeEquivalentTo("rich-text-editor");
    }

    [Fact]
    public void Schema_OffersTheSharedLayoutMode_WithAutoAsTheDefault()
    {
        var schema = new BuiltInComponentSchemas().GetSchemas().Single(candidate => candidate.Type == "TmDocumentEditor");
        var diagram = new BuiltInComponentSchemas().GetSchemas().Single(candidate => candidate.Type == "TmDiagramEditor");

        var prop = schema.Props.Should().ContainSingle(p => p.Name == "layoutMode").Subject;
        prop.Type.Should().Be(PropType.Enum);
        prop.Default.Should().Be("auto");
        prop.Category.Should().Be("Behavior");
        prop.Options.Should().Equal("auto", "desktop", "tablet", "mobile");
        prop.Options.Should().Equal(diagram.Props.Single(p => p.Name == "layoutMode").Options, "the same band values as the other editors (TmNotionEditor's TmLayoutMode: Auto, Desktop, Tablet, Mobile)");
    }

    [Fact]
    public async Task LayoutModeMobile_PaintsThePhoneVariant_AtTheDefaultSize()
    {
        var phone = await RenderAsync(480, 360, ("layoutMode", "mobile"));

        phone.Should().Contain("Comments").And.Contain("Save").And.Contain("More");
        phone.Should().NotContain("Structure");
    }

    [Theory]
    [InlineData("desktop")]
    [InlineData("tablet")]
    public async Task ExplicitDesktopOrTablet_KeepsTheRibbonVariant_EvenInANarrowFrame(string mode)
    {
        var narrow = await RenderAsync(360, 640, ("layoutMode", mode));

        narrow.Should().NotContain("Comments", "an explicit band wins over the frame width");
        narrow.Should().Contain(">B<");
    }

    [Theory]
    [InlineData("auto")]
    [InlineData("nonsense")]
    public async Task AutoAndUnknownLayoutMode_FollowTheFrameWidth(string mode)
    {
        (await RenderAsync(360, 640, ("layoutMode", mode))).Should().Contain("Comments");
        (await RenderAsync(480, 360, ("layoutMode", mode))).Should().NotContain("Comments");
    }

    private static async Task<string> RenderAsync(double width, double height, params (string Key, object Value)[] props)
    {
        var registry = new WireframeComponentRegistry();
        registry.RegisterProvider(new BuiltInStencilPackProvider());
        var page = new WireframePage { Id = "page", Name = "Golden", Width = width + 80, Height = height + 80 };
        var element = new WireframeElement { Id = "sut", Type = "TmDocumentEditor", X = 40, Y = 40, W = width, H = height };
        foreach (var (key, value) in props)
        {
            element.Props[key] = System.Text.Json.JsonSerializer.SerializeToElement(value);
        }

        page.Elements.Add(element);

        var services = new ServiceCollection();
        services.AddLogging();
        return await new WireframeSvgRenderer(registry, services.BuildServiceProvider()).RenderPageAsync(page);
    }
}
