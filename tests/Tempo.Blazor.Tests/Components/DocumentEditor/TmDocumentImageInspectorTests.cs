using Bunit;
using FluentAssertions;
using Tempo.Blazor.Components.DocumentEditor;
using Tempo.Blazor.DocumentEditor.Models;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

public sealed class TmDocumentImageInspectorTests : LocalizationTestBase
{
    [Fact]
    public void ControlsWithoutDelegate_AreNotRendered()
    {
        // Phase 1 / DE-2.0: an inspector control whose callback is not bound would do nothing; it is not drawn.
        var bare = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage(drawing =>
            {
                drawing.Source = DocumentImageSource.Url;
                drawing.Url = "https://example.test/evidence.png";
            })));

        bare.FindAll("[data-testid='document-image-inspector-link']").Should().BeEmpty();
        bare.FindAll("[data-testid='document-image-inspector-decorative']").Should().BeEmpty();
        bare.FindAll("[data-testid='document-image-inspector-lock-anchor']").Should().BeEmpty();
        bare.FindAll("[data-testid='document-image-inspector-bring-forward']").Should().BeEmpty();
        bare.FindAll("[data-testid='document-image-inspector-send-backward']").Should().BeEmpty();
        bare.FindAll("[data-testid='document-image-inspector-section-order']").Should().BeEmpty();
        foreach (var testId in new[]
        {
            "document-image-inspector-alt", "document-image-inspector-caption", "document-image-inspector-caption-toggle",
            "document-image-inspector-width", "document-image-inspector-height", "document-image-inspector-lock-aspect",
            "document-image-inspector-reset-size", "document-image-inspector-wrap-square", "document-image-inspector-align-start",
            "document-image-inspector-position-x", "document-image-inspector-position-y",
            "document-image-inspector-section-size", "document-image-inspector-section-wrap", "document-image-inspector-section-position"
        })
        {
            bare.FindAll($"[data-testid='{testId}']").Should().BeEmpty($"{testId} has no bound callback");
        }
        // The read-only source line replaces the editable URL field.
        bare.Find("[data-testid='document-image-inspector-asset-info']").Should().NotBeNull();

        var wired = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage(drawing =>
            {
                drawing.Source = DocumentImageSource.Url;
                drawing.Url = "https://example.test/evidence.png";
                // a floating picture: an inline one has no offset, anchor paragraph or anchor lock (see InlinePicture_*)
                drawing.Layout = new DocumentObjectLayout { Kind = DocumentObjectLayoutKind.Anchored, Wrap = new DocumentObjectWrap { Mode = DocumentWrapMode.Square } };
            }))
            .Add(p => p.UrlChanged, _ => { })
            .Add(p => p.AltTextChanged, _ => { })
            .Add(p => p.CaptionChanged, _ => { })
            .Add(p => p.SizeChanged, _ => { })
            .Add(p => p.WrapModeChanged, _ => { })
            .Add(p => p.AlignmentChanged, _ => { })
            .Add(p => p.PositionChanged, _ => { })
            .Add(p => p.DecorativeChanged, _ => { })
            .Add(p => p.LockAnchorChanged, _ => { })
            .Add(p => p.BringForward, () => { })
            .Add(p => p.SendBackward, () => { }));

        wired.Find("[data-testid='document-image-inspector-link']").Should().NotBeNull();
        wired.Find("[data-testid='document-image-inspector-decorative']").Should().NotBeNull();
        wired.Find("[data-testid='document-image-inspector-lock-anchor']").Should().NotBeNull();
        wired.Find("[data-testid='document-image-inspector-bring-forward']").Should().NotBeNull();
        wired.Find("[data-testid='document-image-inspector-send-backward']").Should().NotBeNull();
        foreach (var testId in new[]
        {
            "document-image-inspector-alt", "document-image-inspector-caption", "document-image-inspector-caption-toggle",
            "document-image-inspector-width", "document-image-inspector-lock-aspect", "document-image-inspector-reset-size",
            "document-image-inspector-wrap-square", "document-image-inspector-align-start", "document-image-inspector-position-x"
        })
        {
            wired.Find($"[data-testid='{testId}']").Should().NotBeNull($"{testId} renders once its callback is bound");
        }
    }

    [Fact]
    public void Inspector_RendersAltWarning_ForActiveDrawingObject_WhenAltTextIsEmpty()
    {
        var cut = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage()));

        cut.Find("[data-testid='document-image-inspector']").Should().NotBeNull();
        cut.Find("[data-testid='document-image-inspector-alt-warning']")
            .TextContent.Should().Contain("alt text");
    }

    [Fact]
    public void Inspector_AltInput_RaisesAltTextChanged_ForActiveDrawingObject()
    {
        string? received = null;
        var cut = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage(drawing => drawing.AltText = "Old"))
            .Add(p => p.AltTextChanged, value => received = value));

        cut.Find("[data-testid='document-image-inspector-alt']").Change("New alt");

        received.Should().Be("New alt");
    }

    [Fact]
    public void Inspector_DecorativeCheckbox_RaisesDecorativeChangedAndSuppressesAltWarning_ForActiveDrawingObject()
    {
        bool? received = null;
        var cut = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage(drawing => drawing.IsDecorative = true))
            .Add(p => p.AltTextChanged, _ => { })
            .Add(p => p.DecorativeChanged, value => received = value));

        cut.Find("[data-testid='document-image-inspector-decorative']")
            .HasAttribute("checked").Should().BeTrue();
        cut.FindAll("[data-testid='document-image-inspector-alt-warning']").Should().BeEmpty();
        cut.Find("[data-testid='document-image-inspector-alt']")
            .HasAttribute("disabled").Should().BeTrue();

        cut.Find("[data-testid='document-image-inspector-decorative']").Change(false);

        received.Should().BeFalse();
    }

    [Fact]
    public void Inspector_WrapButton_RaisesWrapModeChanged_ForActiveDrawingObject()
    {
        DocumentWrapMode? received = null;
        var cut = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage())
            .Add(p => p.WrapModeChanged, value => received = value));

        cut.Find("[data-testid='document-image-inspector-wrap-square']").Click();

        received.Should().Be(DocumentWrapMode.Square);
    }

    [Fact]
    public void Inspector_WrapButtons_AreIconTilesWithAVisibleLabel_ForActiveDrawingObject()
    {
        // Phase 6 / DE-2.2: the wrap tiles carry their name as visible text under the icon, not as screen-reader-only text.
        var cut = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage())
            .Add(p => p.WrapModeChanged, _ => { }));

        var square = cut.Find("[data-testid='document-image-inspector-wrap-square']");
        square.QuerySelector(".tm-icon").Should().NotBeNull();
        square.QuerySelector(".tm-document-editor__sr-only").Should().BeNull("the label is visible text");
        var label = square.QuerySelector(".tm-document-image-inspector__tile-label")!;
        label.TextContent.Should().Be("Square");
        square.GetAttribute("role").Should().Be("radio");
        square.GetAttribute("aria-checked").Should().Be("false");
        square.HasAttribute("aria-pressed").Should().BeFalse("a single choice is a radio of a group, not a toggle button");
        cut.FindAll("[data-wrap-mode]").Should().HaveCount(7, "seven wrap modes, one tile each");
        cut.Find("[data-testid='document-image-inspector-wrap-inline']").GetAttribute("aria-checked").Should().Be("true");
    }

    [Fact]
    public void Inspector_Alignment_IsASegmentedControlWithText()
    {
        var cut = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage())
            .Add(p => p.AlignmentChanged, _ => { }));

        var group = cut.Find("[data-testid='document-image-inspector-align-center']").ParentElement!;
        group.ClassList.Should().Contain("tm-document-inspector-form__segmented");
        group.GetAttribute("role").Should().Be("radiogroup");
        group.Children.Select(child => child.TextContent.Trim()).Should().Equal("Start", "Center", "End");
        group.QuerySelectorAll(".tm-document-editor__sr-only").Should().BeEmpty();
    }

    [Fact]
    public void Inspector_Anchor_ShowsTheResolvedParagraphText_NotTheBlockId()
    {
        var cut = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage(drawing =>
            {
                drawing.Layout = new DocumentObjectLayout
                {
                    Kind = DocumentObjectLayoutKind.Anchored,
                    Wrap = new DocumentObjectWrap { Mode = DocumentWrapMode.Square },
                    Anchor = new DocumentObjectAnchor { BlockId = "block-7f3a9c" }
                };
            }))
            .Add(p => p.LockAnchorChanged, _ => { })
            .Add(p => p.AnchorText, "Project Aurora si klade za cil vybudovat…"));

        var anchor = cut.Find("[data-testid='document-image-inspector-anchor-paragraph']");
        anchor.TextContent.Should().Contain("Project Aurora si klade za cil vybudovat…");
        anchor.TextContent.Should().NotContain("block-7f3a9c");
    }

    [Fact]
    public void Inspector_Anchor_WithABlockButNoResolvedText_ShowsAGenericLabel_NeverTheBlockId()
    {
        var cut = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage(drawing =>
            {
                drawing.Layout = new DocumentObjectLayout
                {
                    Kind = DocumentObjectLayoutKind.Anchored,
                    Wrap = new DocumentObjectWrap { Mode = DocumentWrapMode.Square },
                    Anchor = new DocumentObjectAnchor { BlockId = "block-7f3a9c" }
                };
            }))
            .Add(p => p.LockAnchorChanged, _ => { }));

        var anchor = cut.Find("[data-testid='document-image-inspector-anchor-paragraph']");
        anchor.TextContent.Should().Contain("Current paragraph").And.NotContain("block-7f3a9c");
    }

    [Fact]
    public void Inspector_NumericFields_CarryTheirUnitAsASuffix()
    {
        var cut = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage(FloatingLayout))
            .Add(p => p.SizeChanged, _ => { })
            .Add(p => p.PositionChanged, _ => { }));

        string Suffix(string testId) => cut.Find($"[data-testid='{testId}']").ParentElement!
            .QuerySelector(".tm-document-inspector-form__suffix")!.TextContent;

        Suffix("document-image-inspector-width").Should().Be("px");
        Suffix("document-image-inspector-height").Should().Be("px");
        Suffix("document-image-inspector-position-x").Should().Be("px");
        Suffix("document-image-inspector-position-y").Should().Be("px");
        Suffix("document-image-inspector-rotation").Should().Be("°");
        cut.Find("[data-testid='document-image-inspector-rotation']").HasAttribute("readonly").Should().BeTrue("rotation editing is backlog");
    }

    [Fact]
    public void Inspector_UnitSuffixes_AreTiedToTheirInputs_NotHiddenFromTheAccessibilityTree()
    {
        var cut = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage(FloatingLayout))
            .Add(p => p.SizeChanged, _ => { })
            .Add(p => p.PositionChanged, _ => { }));

        foreach (var testId in new[]
        {
            "document-image-inspector-width", "document-image-inspector-height", "document-image-inspector-rotation",
            "document-image-inspector-position-x", "document-image-inspector-position-y"
        })
        {
            var input = cut.Find($"[data-testid='{testId}']");
            var suffix = input.ParentElement!.QuerySelector(".tm-document-inspector-form__suffix")!;
            suffix.HasAttribute("aria-hidden").Should().BeFalse($"{testId}: a unit is part of the value's meaning");
            suffix.Id.Should().NotBeNullOrEmpty();
            input.GetAttribute("aria-describedby").Should().Be(suffix.Id);
            input.ParentElement!.ClassList.Should().Contain("tm-document-inspector-form__adorned", "the unit sits inside the field");
        }

        cut.FindAll(".tm-document-inspector-form__suffix").Select(suffix => suffix.Id).Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void Inspector_WrapTiles_UseSevenDistinctIcons()
    {
        var cut = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage())
            .Add(p => p.WrapModeChanged, _ => { }));

        var icons = cut.FindAll("[data-wrap-mode]")
            .Select(tile => tile.QuerySelector(".tm-icon")!.InnerHtml)
            .ToList();

        icons.Should().HaveCount(7);
        icons.Distinct().Should().HaveCount(7, "Tight and Through must not share a picture");
    }

    [Fact]
    public void Inspector_WidthHeightRotation_ShareOneThreeColumnRow()
    {
        var cut = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage())
            .Add(p => p.SizeChanged, _ => { }));

        var row = cut.Find("[data-testid='document-image-inspector-width']").Closest(".tm-document-image-inspector__triple")!;
        row.QuerySelector("[data-testid='document-image-inspector-height']").Should().NotBeNull();
        row.QuerySelector("[data-testid='document-image-inspector-rotation']").Should().NotBeNull();
    }

    [Fact]
    public void Inspector_Sections_AreChevronDisclosures_WithoutFrames()
    {
        var cut = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage())
            .Add(p => p.SizeChanged, _ => { })
            .Add(p => p.WrapModeChanged, _ => { }));

        cut.FindAll("details").Should().BeEmpty("the sections are the shared disclosure pattern, not <details>");
        var toggle = cut.Find("[data-testid='document-image-inspector-section-size-toggle']");
        toggle.GetAttribute("aria-expanded").Should().Be("true");
        toggle.QuerySelector(".tm-document-inspector-form__chevron").Should().NotBeNull();

        var body = cut.Find("#" + toggle.GetAttribute("aria-controls"));
        body.HasAttribute("hidden").Should().BeFalse();
        toggle.Click();
        cut.Find("[data-testid='document-image-inspector-section-size-toggle']").GetAttribute("aria-expanded").Should().Be("false");
        cut.Find("#" + toggle.GetAttribute("aria-controls")).HasAttribute("hidden").Should().BeTrue("a folded body stays in the DOM, hidden");
        cut.Find("[data-testid='document-image-inspector-width']").Should().NotBeNull("its state survives a fold");
    }

    [Fact]
    public void Inspector_Header_UsesTheSharedInspectorHeader_AndCanBeHiddenByTheContextHost()
    {
        var withHeader = Render<TmDocumentImageInspector>(parameters => parameters.Add(p => p.Image, ActiveDrawingImage()));
        withHeader.Find("[data-testid='document-inspector-header'] .tm-document-inspector-header__title").TextContent.Should().Be("Image tools");

        var without = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage())
            .Add(p => p.ShowHeader, false));
        without.FindAll("[data-testid='document-inspector-header']").Should().BeEmpty("the contextual inspector header already names the panel");
    }

    [Fact]
    public void Inspector_CaptionCheckboxReflectsCaption_ForActiveDrawingObject()
    {
        var cut = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage(drawing => drawing.Caption = "Evidence caption"))
            .Add(p => p.CaptionChanged, _ => { }));

        cut.Find("[data-testid='document-image-inspector-caption-toggle']")
            .HasAttribute("checked").Should().BeTrue();
        cut.Find("[data-testid='document-image-inspector-caption']")
            .GetAttribute("value").Should().Be("Evidence caption");
    }

    [Fact]
    public void Inspector_CaptionInput_RaisesCaptionChanged_ForActiveDrawingObject()
    {
        string? received = null;
        var cut = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage(drawing => drawing.Caption = "Old caption"))
            .Add(p => p.CaptionChanged, value => received = value));

        cut.Find("[data-testid='document-image-inspector-caption']").Change("New caption");

        received.Should().Be("New caption");
    }

    [Fact]
    public async Task Inspector_CaptionInput_DebouncesInputChanges_ForActiveDrawingObject()
    {
        string? received = null;
        var cut = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage(drawing => drawing.Caption = "Old caption"))
            .Add(p => p.CaptionChanged, value => received = value));

        cut.Find("[data-testid='document-image-inspector-caption']").Input("Live caption");

        await WaitForCallbackAsync(() => received == "Live caption");
        received.Should().Be("Live caption");
    }

    [Fact]
    public void Inspector_UncheckingCaption_RaisesEmptyCaption_ForActiveDrawingObject()
    {
        string? received = null;
        var cut = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage(drawing => drawing.Caption = "Existing caption"))
            .Add(p => p.CaptionChanged, value => received = value));

        cut.Find("[data-testid='document-image-inspector-caption-toggle']").Change(false);

        received.Should().BeEmpty();
    }

    [Theory]
    [InlineData(DocumentImageHorizontalPosition.Left, "document-image-inspector-align-start")]
    [InlineData(DocumentImageHorizontalPosition.Center, "document-image-inspector-align-center")]
    [InlineData(DocumentImageHorizontalPosition.Right, "document-image-inspector-align-end")]
    public void Inspector_UsesDrawingLayoutHorizontalPosition_ForActiveAlignment(
        DocumentImageHorizontalPosition horizontalPosition,
        string activeTestId)
    {
        var cut = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage(drawing =>
            {
                drawing.Layout = new DocumentObjectLayout
                {
                    Kind = DocumentObjectLayoutKind.Anchored,
                    Wrap = new DocumentObjectWrap { Mode = DocumentWrapMode.Square },
                    Position = new DocumentObjectPosition { HorizontalAlignment = horizontalPosition }
                };
            }))
            .Add(p => p.AlignmentChanged, _ => { }));

        cut.Find($"[data-testid='{activeTestId}']").GetAttribute("aria-checked")
            .Should().Be("true");
        cut.FindAll("[data-testid^='document-image-inspector-align-'][aria-checked='true']").Should().ContainSingle();
    }

    [Fact]
    public void Inspector_SizeInput_RaisesSizeChanged_ForActiveDrawingObject()
    {
        DocumentImageSize? received = null;
        var cut = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage(drawing => drawing.Size = new DocumentImageSize { Width = 120, Height = 80 }))
            .Add(p => p.SizeChanged, value => received = value));

        cut.Find("[data-testid='document-image-inspector-width']").Change("240");

        received.Should().NotBeNull();
        received!.Width.Should().Be(240);
        received.Height.Should().Be(80);
    }

    [Fact]
    public async Task Inspector_SizeInput_DebouncesInputChanges_ForActiveDrawingObject()
    {
        DocumentImageSize? received = null;
        var cut = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage(drawing => drawing.Size = new DocumentImageSize { Width = 120, Height = 80 }))
            .Add(p => p.SizeChanged, value => received = value));

        cut.Find("[data-testid='document-image-inspector-width']").Input("260");

        await WaitForCallbackAsync(() => received is not null);
        received.Should().NotBeNull();
        received!.Width.Should().Be(260);
        received.Height.Should().Be(80);
    }

    [Fact]
    public async Task Inspector_UrlInput_DebouncesInputChanges_ForActiveDrawingUrlImages()
    {
        string? received = null;
        var cut = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage(drawing =>
            {
                drawing.Source = DocumentImageSource.Url;
                drawing.Url = "https://old.example/image.png";
            }))
            .Add(p => p.UrlChanged, value => received = value));

        cut.Find("[data-testid='document-image-inspector-link']")
            .GetAttribute("value").Should().Be("https://old.example/image.png");
        cut.Find("[data-testid='document-image-inspector-link']").Input("https://new.example");

        await WaitForCallbackAsync(() => received == "https://new.example");
        received.Should().Be("https://new.example");
    }

    [Fact]
    public void Inspector_HidesLinkInput_ForActiveDrawingAssetImages()
    {
        var cut = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage(drawing =>
            {
                drawing.Source = DocumentImageSource.Asset;
                drawing.AssetId = "evidence";
            })));

        cut.FindAll("[data-testid='document-image-inspector-link']").Should().BeEmpty();
    }

    [Fact]
    public void Inspector_HidesUrlInput_ForActiveDrawingEmbeddedDataImages()
    {
        var cut = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage(drawing =>
            {
                drawing.Source = DocumentImageSource.Url;
                drawing.Url = "data:image/png;base64,iVBORw0KGgo=";
            })));

        cut.FindAll("[data-testid='document-image-inspector-link']").Should().BeEmpty();
    }

    // Debounce callback (CaptionChanged/SizeChanged/UrlChanged) nemění stav komponenty → bUnit
    // render-triggered čekání (WaitForAssertion/WaitForState) ho nezachytí a navíc blokuje dispatcher,
    // na který se callback marshaluje. Async poll s yieldem pustí dispatcher a adaptivně počká (robustní
    // vůči paralelní zátěži, na rozdíl od fixní Task.Delay).
    private static async Task WaitForCallbackAsync(Func<bool> condition, int timeoutMs = 2000)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (!condition() && DateTime.UtcNow < deadline)
        {
            await Task.Delay(20);
        }
    }

    // Phase 39 fix round: an inline picture sits in its paragraph - no offset, no anchor paragraph, no anchor lock - and its alignment is the paragraph's.
    [Fact]
    public void InlinePicture_OffersNoOffsetAnchorOrLock_ButKeepsTheAlignment_AndExplainsIt()
    {
        var cut = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage())
            .Add(p => p.AlignmentChanged, _ => { })
            .Add(p => p.PositionChanged, _ => { })
            .Add(p => p.LockAnchorChanged, _ => { }));

        foreach (var testId in new[] { "document-image-inspector-position-x", "document-image-inspector-position-y", "document-image-inspector-anchor-paragraph", "document-image-inspector-lock-anchor" })
        {
            cut.FindAll($"[data-testid='{testId}']").Should().BeEmpty($"{testId}: not offered for an inline picture (hidden, not disabled)");
        }

        cut.Find("[data-testid='document-image-inspector-align-end']").Should().NotBeNull("the alignment stays");
        var group = cut.Find("[role='radiogroup'][aria-labelledby]:has([data-testid='document-image-inspector-align-start'])");
        var hint = cut.Find("[data-testid='document-image-inspector-align-hint']");
        hint.TextContent.Should().Be("Aligns the paragraph the picture sits in");
        group.GetAttribute("aria-describedby").Should().Be(hint.Id, "the radiogroup is described by the hint");
    }

    [Fact]
    public void FloatingPicture_OffersTheOffsetAnchorAndLock_AndNoInlineHint()
    {
        var cut = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, ActiveDrawingImage(FloatingLayout))
            .Add(p => p.AlignmentChanged, _ => { })
            .Add(p => p.PositionChanged, _ => { })
            .Add(p => p.LockAnchorChanged, _ => { }));

        foreach (var testId in new[] { "document-image-inspector-position-x", "document-image-inspector-position-y", "document-image-inspector-anchor-paragraph", "document-image-inspector-lock-anchor" })
        {
            cut.Find($"[data-testid='{testId}']").Should().NotBeNull(testId);
        }

        cut.FindAll("[data-testid='document-image-inspector-align-hint']").Should().BeEmpty();
        cut.Find("[role='radiogroup'][aria-labelledby]:has([data-testid='document-image-inspector-align-start'])").HasAttribute("aria-describedby").Should().BeFalse();
    }

    [Fact]
    public void TheRoot_HasNoExplicitRole_AndIsNamedOnlyWhenItStandsAlone()
    {
        var standalone = Render<TmDocumentImageInspector>(parameters => parameters.Add(p => p.Image, ActiveDrawingImage()));
        var root = standalone.Find("[data-testid='document-image-inspector']");
        root.TagName.Should().Be("SECTION");
        root.HasAttribute("role").Should().BeFalse("a named <section> is the region landmark; no explicit role");
        root.GetAttribute("aria-label").Should().NotBeNullOrWhiteSpace("standing alone it is a named region");

        var hosted = Render<TmDocumentImageInspector>(parameters => parameters.Add(p => p.Image, ActiveDrawingImage()).Add(p => p.ShowHeader, false));
        var hostedRoot = hosted.Find("[data-testid='document-image-inspector']");
        hostedRoot.HasAttribute("role").Should().BeFalse();
        hostedRoot.HasAttribute("aria-label").Should().BeFalse("hosted in the side panel (the landmark) it is an unnamed box: no region inside a region");
    }

    private static void FloatingLayout(DocumentDrawingRun drawing)
        => drawing.Layout = new DocumentObjectLayout { Kind = DocumentObjectLayoutKind.Anchored, Wrap = new DocumentObjectWrap { Mode = DocumentWrapMode.Square } };

    private static ImageBlockContent ActiveDrawingImage(Action<DocumentDrawingRun>? configure = null)
    {
        var drawing = new DocumentDrawingRun
        {
            Id = "active-drawing-inline",
            ObjectId = "active-drawing-object",
            Source = DocumentImageSource.Url,
            Url = "https://example.test/drawing.png",
            AltText = string.Empty,
            Size = new DocumentImageSize { Width = 120, Height = 80 },
            NaturalSize = new DocumentImageSize { Width = 240, Height = 160 },
            Layout = DocumentObjectLayout.Inline()
        };
        configure?.Invoke(drawing);

        return new ImageBlockContent
        {
            Source = drawing.Source,
            Url = drawing.Url,
            AssetId = drawing.AssetId,
            AltText = drawing.AltText,
            IsDecorative = drawing.IsDecorative,
            Caption = drawing.Caption,
            Size = drawing.Size,
            NaturalSize = drawing.NaturalSize,
            Layout = drawing.Layout,
            LinkUrl = drawing.LinkUrl
        };
    }
}
