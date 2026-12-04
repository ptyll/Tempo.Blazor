using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Web;
using Tempo.Blazor.Components.DocumentEditor;
using Tempo.Blazor.DocumentEditor.Models;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

/// <summary>
/// Redesign plan 146c7e1b, phase 29 (decision DE-IMAGE-TILES-RADIOGROUP): the single-choice tiles of the image inspector (wrap modes, alignment) and of the wrap panel (wrap
/// modes, position) are radio groups - the pattern of DE-ALIGNMENT-RADIOGROUP: role=radio + aria-checked, ONE roving tab stop on the checked radio, arrows / Home / End move AND check.
/// </summary>
public sealed class DocumentImageRadioGroupTests : LocalizationTestBase
{
    private const string MenuKeysModule = "./_content/Tempo.Blazor.DocumentEditor/js/document-editor/interop/menu-keys.mjs";

    private static ImageBlockContent Image(DocumentWrapMode wrap = DocumentWrapMode.Inline, DocumentImageHorizontalPosition? position = null)
    {
        var layout = DocumentObjectLayout.Inline();
        layout.Wrap = new DocumentObjectWrap { Mode = wrap };
        if (position is { } horizontal)
        {
            layout.Position = new DocumentObjectPosition { HorizontalAlignment = horizontal };
        }

        return new ImageBlockContent
        {
            Source = DocumentImageSource.Url,
            Url = "https://example.test/picture.png",
            Size = new DocumentImageSize { Width = 120, Height = 80 },
            NaturalSize = new DocumentImageSize { Width = 240, Height = 160 },
            Layout = layout,
        };
    }

    // ─── the inspector ───────────────────────────────────────────────────────────────────────────

    private IRenderedComponent<TmDocumentImageInspector> RenderInspector(
        DocumentWrapMode wrap = DocumentWrapMode.Square,
        Action<DocumentWrapMode>? wrapChanged = null,
        Action<DocumentImageAlignment>? alignChanged = null)
        => Render<TmDocumentImageInspector>(p => p
            .Add(x => x.Image, Image(wrap))
            .Add(x => x.WrapModeChanged, mode => wrapChanged?.Invoke(mode))
            .Add(x => x.AlignmentChanged, alignment => alignChanged?.Invoke(alignment)));

    [Fact]
    public void Inspector_WrapTiles_AreARadioGroupNamedByTheirVisibleLabel()
    {
        var cut = RenderInspector();

        var tiles = cut.FindAll("[data-wrap-mode]");
        var group = tiles[0].ParentElement!;
        group.GetAttribute("role").Should().Be("radiogroup");
        cut.Find("#" + group.GetAttribute("aria-labelledby")).TextContent.Should().Be("Wrap text");
        group.HasAttribute("aria-label").Should().BeFalse("the visible label names the group");
        tiles.Should().OnlyContain(tile => tile.GetAttribute("role") == "radio" && !tile.HasAttribute("aria-pressed"));
        tiles.Select(tile => tile.GetAttribute("aria-checked")).Should().Equal("false", "true", "false", "false", "false", "false", "false");
    }

    [Fact]
    public void Inspector_WrapTiles_HaveOneRovingTabStop_OnTheCheckedTile()
    {
        var cut = RenderInspector(DocumentWrapMode.TopBottom);

        cut.FindAll("[data-wrap-mode]").Select(tile => tile.GetAttribute("tabindex"))
            .Should().Equal("-1", "-1", "-1", "-1", "0", "-1", "-1");
    }

    [Theory]
    [InlineData(DocumentWrapMode.Inline, "ArrowRight", DocumentWrapMode.Square)]
    [InlineData(DocumentWrapMode.Inline, "ArrowDown", DocumentWrapMode.Square)]
    [InlineData(DocumentWrapMode.Inline, "ArrowLeft", DocumentWrapMode.InFrontOfText)]
    [InlineData(DocumentWrapMode.InFrontOfText, "ArrowRight", DocumentWrapMode.Inline)]
    [InlineData(DocumentWrapMode.Square, "ArrowUp", DocumentWrapMode.Inline)]
    [InlineData(DocumentWrapMode.Square, "Home", DocumentWrapMode.Inline)]
    [InlineData(DocumentWrapMode.Square, "End", DocumentWrapMode.InFrontOfText)]
    public void Inspector_WrapTiles_ArrowsAndHomeEnd_CheckTheTileTheyMoveTo(DocumentWrapMode from, string key, DocumentWrapMode expected)
    {
        DocumentWrapMode? received = null;
        var cut = RenderInspector(from, mode => received = mode);

        cut.Find($"[data-wrap-mode='{from}']").KeyDown(new KeyboardEventArgs { Key = key });

        received.Should().Be(expected);
    }

    [Theory]
    [InlineData("Tab")]
    [InlineData("Enter")]
    [InlineData(" ")]
    public void Inspector_WrapTiles_OtherKeys_ChangeNothing(string key)
    {
        var raised = 0;
        var cut = RenderInspector(DocumentWrapMode.Square, _ => raised++);

        cut.Find("[data-wrap-mode='Square']").KeyDown(new KeyboardEventArgs { Key = key });

        raised.Should().Be(0, "Tab leaves the group; Enter and Space reach the native click of the button");
    }

    [Fact]
    public void Inspector_WrapTile_Click_StillChoosesIt()
    {
        DocumentWrapMode? received = null;
        var cut = RenderInspector(DocumentWrapMode.Square, mode => received = mode);

        cut.Find("[data-wrap-mode='TopBottom']").Click();

        received.Should().Be(DocumentWrapMode.TopBottom);
    }

    [Fact]
    public void Inspector_Alignment_IsARadioGroup_WithOneRovingTabStop_AndArrowKeys()
    {
        DocumentImageAlignment? received = null;
        var cut = RenderInspector(alignChanged: alignment => received = alignment);

        var radios = cut.FindAll("[data-testid^='document-image-inspector-align-']");
        radios[0].ParentElement!.GetAttribute("role").Should().Be("radiogroup");
        radios.Should().OnlyContain(radio => radio.GetAttribute("role") == "radio" && !radio.HasAttribute("aria-pressed"));
        radios.Select(radio => radio.GetAttribute("aria-checked")).Should().Equal("false", "true", "false");
        radios.Select(radio => radio.GetAttribute("tabindex")).Should().Equal("-1", "0", "-1");

        cut.Find("[data-testid='document-image-inspector-align-center']").KeyDown(new KeyboardEventArgs { Key = "End" });
        received.Should().Be(DocumentImageAlignment.End);
    }

    [Fact]
    public void Inspector_IsAKeyboardEdit_OnlyWhileAnArrowChoiceIsBeingReported()
    {
        bool? duringArrow = null;
        bool? duringClick = null;
        IRenderedComponent<TmDocumentImageInspector> cut = null!;
        cut = Render<TmDocumentImageInspector>(p => p
            .Add(x => x.Image, Image(DocumentWrapMode.Square))
            .Add(x => x.WrapModeChanged, _ =>
            {
                if (duringClick is null) duringClick = cut.Instance.IsKeyboardEdit;
                else duringArrow = cut.Instance.IsKeyboardEdit;
            }));

        cut.Find("[data-wrap-mode='TopBottom']").Click();
        cut.Find("[data-wrap-mode='Square']").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });

        duringClick.Should().BeFalse("a click returns the focus to the document");
        duringArrow.Should().BeTrue("an arrow keeps the focus on the radio");
        cut.Instance.IsKeyboardEdit.Should().BeFalse();
    }

    [Fact]
    public void Inspector_AttachesTheKeyGuard_ToEachGroupOnceItIsRendered_NotAtTheFirstRenderOfAnAbsentGroup()
    {
        var module = JSInterop.SetupModule(MenuKeysModule);
        module.SetupVoid("attachMenuKeys", _ => true).SetVoidResult();
        module.SetupVoid("detachMenuKeys", _ => true).SetVoidResult();

        // First render: NO callback is bound, so neither group exists (default ElementReference).
        var cut = Render<TmDocumentImageInspector>(p => p.Add(x => x.Image, Image(DocumentWrapMode.Square)));
        cut.WaitForAssertion(() => cut.FindAll("[role='radiogroup']").Should().BeEmpty());
        module.Invocations["attachMenuKeys"].Should().BeEmpty("no group exists yet: attaching would hand the module an empty element reference");

        // A later render binds the wrap callback: the wrap group appears and gets its guard.
        cut.Render(p => p.Add(x => x.WrapModeChanged, _ => { }));
        cut.WaitForAssertion(() => module.Invocations["attachMenuKeys"].Should().ContainSingle());

        // And the alignment group, rendered later still, gets its own.
        cut.Render(p => p.Add(x => x.AlignmentChanged, _ => { }));
        cut.WaitForAssertion(() => module.Invocations["attachMenuKeys"].Should().HaveCount(2));
    }

    // ─── the wrap panel ──────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Panel_WrapModes_AreARadioGroup_WithOneRovingTabStop()
    {
        var cut = Render<TmDocumentImageWrapPanel>(p => p.Add(x => x.CurrentWrapMode, DocumentWrapMode.Square));

        var radios = cut.FindAll("[data-wrap-mode]");
        var group = radios[0].ParentElement!;
        group.GetAttribute("role").Should().Be("radiogroup");
        cut.Find("#" + group.GetAttribute("aria-labelledby")).TextContent.Should().Be("Wrap text");
        radios.Should().OnlyContain(radio => radio.GetAttribute("role") == "radio" && !radio.HasAttribute("aria-pressed"));
        radios.Select(radio => radio.GetAttribute("aria-checked")).Should().Equal("false", "true", "false", "false", "false", "false", "false");
        radios.Select(radio => radio.GetAttribute("tabindex")).Should().Equal("-1", "0", "-1", "-1", "-1", "-1", "-1");
    }

    [Fact]
    public void Panel_ShortSet_WrapsTheArrowsAtTheRadiosItRenders()
    {
        DocumentWrapMode? received = null;
        var cut = Render<TmDocumentImageWrapPanel>(p => p
            .Add(x => x.ShortSet, true)
            .Add(x => x.CurrentWrapMode, DocumentWrapMode.TopBottom)
            .Add(x => x.OnWrapModeChanged, mode => received = mode));

        cut.FindAll("[data-wrap-mode]").Select(radio => radio.GetAttribute("data-wrap-mode")).Should().Equal("Inline", "Square", "TopBottom");

        cut.Find("[data-wrap-mode='TopBottom']").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        received.Should().Be(DocumentWrapMode.Inline, "the last RENDERED radio wraps to the first, not to a hidden mode");

        cut.Find("[data-wrap-mode='Inline']").KeyDown(new KeyboardEventArgs { Key = "End" });
        received.Should().Be(DocumentWrapMode.TopBottom, "End is the last RENDERED radio");
    }

    [Fact]
    public void Panel_Position_IsARadioGroup_AndAnUnsetPositionKeepsTheFirstRadioAsTheTabStop()
    {
        DocumentImageHorizontalPosition? received = null;
        var cut = Render<TmDocumentImageWrapPanel>(p => p
            .Add(x => x.CurrentWrapMode, DocumentWrapMode.Square)
            .Add(x => x.OnHorizontalPositionChanged, position => received = position));

        var radios = cut.FindAll("[data-testid^='document-image-position-']");
        radios[0].ParentElement!.GetAttribute("role").Should().Be("radiogroup");
        radios.Select(radio => radio.GetAttribute("aria-checked")).Should().Equal("false", "false", "false");
        radios.Select(radio => radio.GetAttribute("tabindex")).Should().Equal("0", "-1", "-1");

        cut.Find("[data-testid='document-image-position-left']").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        received.Should().Be(DocumentImageHorizontalPosition.Center);
    }

    [Fact]
    public void Panel_ActionsOnly_RendersNoGroup_AndTheLaterGroupGetsItsKeyGuard()
    {
        var module = JSInterop.SetupModule(MenuKeysModule);
        module.SetupVoid("attachMenuKeys", _ => true).SetVoidResult();
        module.SetupVoid("detachMenuKeys", _ => true).SetVoidResult();

        var cut = Render<TmDocumentImageWrapPanel>(p => p.Add(x => x.ActionsOnly, true));
        cut.FindAll("[role='radiogroup']").Should().BeEmpty();
        module.Invocations["attachMenuKeys"].Should().BeEmpty();

        cut.Render(p => p.Add(x => x.ActionsOnly, false));

        cut.WaitForAssertion(() => module.Invocations["attachMenuKeys"].Should().ContainSingle("the wrap group exists now (Inline mode has no position group)"));
    }
}
