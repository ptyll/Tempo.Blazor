using System.Reflection;
using System.Text.Json;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using FluentAssertions;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.DocumentEditor;
using Tempo.Blazor.Components.DocumentEditor.Registry;
using Tempo.Blazor.DocumentEditor.Models;
using Tempo.Blazor.DocumentEditor.Services;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

/// <summary>
/// Redesign plan 146c7e1b, phase 19: the PHONE SURFACE contract (decision G2: viewing plus light edits). The tables below ARE the contract: what a phone
/// reaches through the ribbon, the command palette, the mini toolbars and the sheets, compared with a tablet. Every tablet-only entry point a phone must NOT
/// have is listed once, with its mechanism, and <c>docs/document-editor-tablet-mobile.md</c> ("Phone surface") has to name each of them.
/// </summary>
public sealed class DocumentEditorPhoneSurfaceTests : LocalizationTestBase
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>
    /// The editor's debounced toolbar/format sync (200 ms) reads the mocked engine back and reports "nothing selected", which closes the mini toolbar a test has
    /// just opened. On the wall clock a loaded machine decides whether that happens before the assertion; a fake clock keeps the sync from ever firing by itself
    /// (the same fix as <c>TmDocumentEditorInspectorContextTests</c>).
    /// </summary>
    private readonly FakeTimeProvider _clock = new();

    public DocumentEditorPhoneSurfaceTests() => Services.AddSingleton<TimeProvider>(_clock);

    /// <summary>The REGISTERED commands a phone must not offer (hidden in the palette, disabled everywhere): the tablet-and-up set of decision G2.</summary>
    private static readonly string[] TabletOnlyRegistryCommands =
        ["insertEquation", "cellProperties", "compareDocuments", "insertSigningField", "showRuler", "showBlocks", "protectDocument", "markEditableRegion", "mergeTableCells", "splitTableCell"];

    /// <summary>The ribbon tabs of a phone; the tablet adds Math, Layout and References.</summary>
    private static readonly string[] PhoneTabs = ["home", "insert", "review", "view"];

    /// <summary>
    /// The ribbon commands a tablet has and a phone does NOT, per tab (the whole table of differences; a tab absent from it is identical). A tab the phone does
    /// not render (math, layout, references) appears with every command of the tablet's tab.
    /// </summary>
    private static readonly Dictionary<string, string[]> TabletOnlyRibbonCommands = new()
    {
        ["insert"] = ["insertEquation"],
        ["review"] = ["compareDocuments", "markEditableRegion", "protectDocument"],
        ["view"] = ["showBlocks", "showRuler"],
    };

    private static readonly string[] TabletOnlyTabs = ["math", "layout", "references"];

    private IRenderedComponent<TmDocumentEditor> RenderEditor(TmLayoutMode mode, Action<ComponentParameterCollectionBuilder<TmDocumentEditor>>? configure = null)
    {
        var provider = new InMemoryDocumentEditorProvider();
        provider.SeedContractDocument("doc-1");
        var cut = RenderDocumentEditor(parameters =>
        {
            parameters.Add(p => p.DocumentId, "doc-1")
                .Add(p => p.Provider, provider)
                .Add(p => p.LayoutMode, mode);
            configure?.Invoke(parameters);
        });
        cut.WaitForAssertion(() => cut.Find("[data-testid='document-canvas-engine-host']").Should().NotBeNull());
        var host = cut.FindComponent<TmDocumentCanvasEngineHost>();
        cut.InvokeAsync(() => host.Instance.OnCanvasEngineReady("{}")).GetAwaiter().GetResult();
        return cut;
    }

    private static string[] RibbonCommands(IRenderedComponent<TmDocumentEditor> cut, string tab)
    {
        cut.Find($"[data-testid='document-ribbon-tab-{tab}']").Click();
        return cut.FindAll("[data-testid='document-ribbon-toolbar'] [data-command]")
            .Select(e => e.GetAttribute("data-command")!).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToArray();
    }

    private static string[] RibbonTabs(IRenderedComponent<TmDocumentEditor> cut)
        => cut.FindAll("[data-testid^='document-ribbon-tab-']").Select(e => e.GetAttribute("data-testid")!["document-ribbon-tab-".Length..]).ToArray();

    private static async Task<DocumentEditorCommandRegistry> RegistryOfAsync(IRenderedComponent<TmDocumentEditor> cut)
    {
        var refresh = typeof(TmDocumentEditor).GetMethod("RefreshCommandRegistryAsync", Instance)!;
        await cut.InvokeAsync(() => (Task)refresh.Invoke(cut.Instance, null)!);
        return (DocumentEditorCommandRegistry)typeof(TmDocumentEditor).GetField("_commandRegistry", Instance)!.GetValue(cut.Instance)!;
    }

    // ── the registry and the palette ───────────────────────────────────────

    [Fact]
    public void PhoneRestrictedCommands_AreTheTabletOnlyRegistrySet()
    {
        DocumentEditorCommandRegistry.PhoneRestrictedCommands
            .Where(name => name != "toggleRuler")
            .Should().BeEquivalentTo(TabletOnlyRegistryCommands, "this table is the contract of decision G2; toggleRuler is the alias of showRuler");
        DocumentEditorCommandRegistry.PhoneRestrictedCommands.Should().Contain("toggleRuler");
    }

    [Fact]
    public async Task Registry_OnAPhone_HidesAndDisablesTheTabletOnlyCommands_AndATabletOffersThem()
    {
        var phone = await RegistryOfAsync(RenderEditor(TmLayoutMode.Mobile));
        var tablet = await RegistryOfAsync(RenderEditor(TmLayoutMode.Tablet));

        var registered = TabletOnlyRegistryCommands.Where(name => phone.GetState(name) is not null).ToList();
        registered.Should().Contain(["insertEquation", "compareDocuments", "showRuler", "showBlocks", "cellProperties"], "the contract names registered commands only");
        foreach (var name in registered)
        {
            phone.GetState(name)!.IsVisible.Should().BeFalse($"{name} is tablet-and-up: a phone does not list it");
            phone.GetState(name)!.IsEnabled.Should().BeFalse($"{name} cannot run on a phone");
        }

        foreach (var name in new[] { "insertEquation", "compareDocuments", "showRuler", "showBlocks" })
        {
            tablet.GetState(name)!.IsVisible.Should().BeTrue($"{name} is a tablet command");
            tablet.GetState(name)!.IsEnabled.Should().BeTrue();
        }
    }

    [Fact]
    public async Task CommandPalette_OnAPhone_DoesNotListTheTabletOnlyCommands_ButATabletDoes()
    {
        var phone = await RegistryOfAsync(RenderEditor(TmLayoutMode.Mobile));
        var tablet = await RegistryOfAsync(RenderEditor(TmLayoutMode.Tablet));

        var phonePalette = Render<TmDocumentCommandPalette>(p => p.Add(x => x.IsOpen, true).Add(x => x.Commands, phone.CurrentState));
        var tabletPalette = Render<TmDocumentCommandPalette>(p => p.Add(x => x.IsOpen, true).Add(x => x.Commands, tablet.CurrentState));

        phonePalette.FindAll("[data-command='bold']").Should().HaveCount(1, "positive anchor: the palette of a phone does list what a phone can do");
        foreach (var name in new[] { "showRuler", "showBlocks", "insertEquation", "compareDocuments", "protectDocument", "markEditableRegion", "mergeTableCells", "splitTableCell" })
        {
            phonePalette.FindAll($"[data-command='{name}']").Should().BeEmpty($"the palette of a phone has no {name}");
            tabletPalette.FindAll($"[data-command='{name}']").Should().HaveCount(1, $"the palette of a tablet lists {name}");
        }

        phonePalette.FindAll("[data-testid='document-command-palette-item']").Should().NotBeEmpty("the viewing and light-edit commands stay");
    }

    // ── the ribbon: the phone-surface table ────────────────────────────────

    [Fact]
    public void Ribbon_OfAPhone_HasTheFourTabsAndNoTabletOnlyOne()
    {
        var phone = RenderEditor(TmLayoutMode.Mobile);
        var tablet = RenderEditor(TmLayoutMode.Tablet);

        RibbonTabs(phone).Should().BeEquivalentTo(PhoneTabs);
        RibbonTabs(tablet).Should().BeEquivalentTo(PhoneTabs.Concat(TabletOnlyTabs), "the tablet adds exactly Math, Layout and References");
    }

    [Theory]
    [InlineData("home")]
    [InlineData("insert")]
    [InlineData("review")]
    [InlineData("view")]
    public void Ribbon_OfAPhone_IsTheTabletsTabMinusTheTabletOnlyCommands(string tab)
    {
        var phone = RibbonCommands(RenderEditor(TmLayoutMode.Mobile), tab);
        var tablet = RibbonCommands(RenderEditor(TmLayoutMode.Tablet), tab);

        var expectedMissing = TabletOnlyRibbonCommands.GetValueOrDefault(tab, []);
        tablet.Except(phone).OrderBy(x => x, StringComparer.Ordinal).Should().Equal(expectedMissing.OrderBy(x => x, StringComparer.Ordinal),
            $"the {tab} tab of a phone differs from the tablet's by exactly the tablet-only commands");
        phone.Except(tablet).Should().BeEmpty("a phone never has a ribbon command a tablet lacks");
    }

    [Fact]
    public void ViewTab_OfAPhone_HasNoRulerAndNoBlocks_ButKeepsTheReadersZoom()
    {
        var cut = RenderEditor(TmLayoutMode.Mobile);

        cut.Find("[data-testid='document-ribbon-tab-view']").Click();

        cut.FindAll("[data-testid='document-toggle-ruler']").Should().BeEmpty();
        cut.FindAll("[data-testid='document-show-blocks']").Should().BeEmpty();
        cut.FindAll("[data-testid='document-zoom-in']").Should().HaveCount(1, "the zoom is the reader's way to a readable size on a phone");
        cut.FindAll("[data-testid='document-zoom-out']").Should().HaveCount(1);
    }

    [Fact]
    public void ViewTab_OfATablet_HasTheRulerAndTheBlocks()
    {
        var cut = RenderEditor(TmLayoutMode.Tablet);

        cut.Find("[data-testid='document-ribbon-tab-view']").Click();

        cut.FindAll("[data-testid='document-toggle-ruler']").Should().HaveCount(1);
        cut.FindAll("[data-testid='document-show-blocks']").Should().HaveCount(1);
    }

    // ── the object surfaces ────────────────────────────────────────────────

    private static async Task SelectImageWithMiniToolbarAsync(IRenderedComponent<TmDocumentEditor> cut, string wrapMode)
    {
        var sync = typeof(TmDocumentEditor).GetMethod("SyncCanvasActiveImage", Instance)!;
        await cut.InvokeAsync(() => sync.Invoke(cut.Instance, [new TmDocumentCanvasEngineHost.CanvasEngineImageState
        {
            ObjectId = "drawing-1", BlockId = "block-1", RunId = "run-1", Url = "https://example.test/picture.png",
            AltText = "A picture", Width = 144, Height = 96, WrapMode = wrapMode
        }]));
        var host = cut.FindComponent<TmDocumentCanvasEngineHost>();
        var json = JsonSerializer.Serialize(new WysiwygMiniToolbarRequest
        {
            IsVisible = true,
            Reason = "canvas-object-selection",
            Left = 120, Top = 200, Width = 220, Height = 40,
            Selection = new WysiwygSelectionSnapshot { IsCollapsed = true, ObjectSelection = new WysiwygObjectSelectionSnapshot { ObjectId = "drawing-1" } }
        }, DocumentEditorJson.Options);
        await cut.InvokeAsync(() => host.Instance.OnCanvasMiniToolbarChanged(json));
        cut.Render();
    }

    [Fact]
    public async Task ImageMiniToolbar_OnAPhone_IsTheShortSet()
    {
        var cut = RenderEditor(TmLayoutMode.Mobile);
        await SelectImageWithMiniToolbarAsync(cut, "square");

        cut.WaitForAssertion(() => cut.Find("[data-testid='document-image-wrap-panel']").GetAttribute("data-short-set").Should().Be("true"));
        cut.FindAll("[data-testid='document-image-wrap-panel'] [data-wrap-mode]").Select(b => b.GetAttribute("data-wrap-mode")).Should().Equal("Inline", "Square", "TopBottom");
        foreach (var advanced in new[] { "document-image-distance-group", "document-image-anchor-group", "document-image-lock-anchor", "document-image-position-left" })
        {
            cut.FindAll($"[data-testid='{advanced}']").Should().BeEmpty($"{advanced} is a tablet-and-up property of an image");
        }

        cut.FindAll("[data-testid='document-image-caption-toggle']").Should().HaveCount(1);
        cut.FindAll("[data-testid='document-image-alt-text']").Should().HaveCount(1);
    }

    [Fact]
    public async Task ImageMiniToolbar_OnATablet_IsTheFirstRowWhileTheInspectorSheetIsOpen_AndKeepsEveryWrapModeAndTheAdvancedGroupsOtherwise()
    {
        var cut = RenderEditor(TmLayoutMode.Tablet);
        await SelectImageWithMiniToolbarAsync(cut, "square");

        // the deliberate selection opened the inspector sheet: its sections are the wrapping, the distances and the lock, so the card repeats none of them (phase 20)
        cut.WaitForAssertion(() => cut.Find("[data-testid='document-image-wrap-panel']").GetAttribute("data-actions-only").Should().Be("true"));
        cut.FindAll("[data-testid='document-image-wrap-panel'] [data-wrap-mode]").Should().BeEmpty();

        await cut.InvokeAsync(() => typeof(TmDocumentEditor).GetMethod("CloseSidePanel", Instance)!.Invoke(cut.Instance, null));
        cut.Render();

        cut.Find("[data-testid='document-image-wrap-panel']").HasAttribute("data-short-set").Should().BeFalse();
        cut.Find("[data-testid='document-image-wrap-panel']").HasAttribute("data-actions-only").Should().BeFalse();
        cut.FindAll("[data-testid='document-image-wrap-panel'] [data-wrap-mode]").Should().HaveCount(7);
        cut.FindAll("[data-testid='document-image-distance-group']").Should().HaveCount(1);
        cut.FindAll("[data-testid='document-image-lock-anchor']").Should().HaveCount(1);
    }

    [Theory]
    [InlineData(TmLayoutMode.Mobile, false)]
    [InlineData(TmLayoutMode.Tablet, true)]
    public async Task TableContextMenu_OffersTheCellPropertiesOnATabletOnly(TmLayoutMode mode, bool cellProperties)
    {
        var cut = RenderEditor(mode);
        var host = cut.FindComponent<TmDocumentCanvasEngineHost>();
        var json = JsonSerializer.Serialize(new TmDocumentCanvasEngineHost.CanvasEngineContextMenuRequest
        {
            X = 200, Y = 120, InTable = true, TableId = "table-1", CellId = "cell-1",
            Selection = new WysiwygSelectionSnapshot { Region = "TableCell", AnchorBlockId = "cell-block-1", ActiveTableCellId = "cell-1", TableCellPath = "table-1/row-0/cell-1", IsCollapsed = true }
        }, DocumentEditorJson.Options);
        await cut.InvokeAsync(() => host.Instance.OnCanvasContextMenuRequested(json));

        cut.WaitForAssertion(() => cut.Find("[data-testid='document-table-context-menu']").Should().NotBeNull());
        cut.FindAll("[data-testid='document-table-cell-properties']").Should().HaveCount(cellProperties ? 1 : 0);
        foreach (var authoring in new[] { "document-table-merge-cells", "document-table-split-cell", "document-table-toggle-header" })
        {
            cut.FindAll($"[data-testid='{authoring}']").Should().HaveCount(cellProperties ? 1 : 0, $"{authoring} is tablet-and-up table authoring (decision G2)");
        }

        cut.FindAll("[data-testid='document-table-delete-row']").Should().HaveCount(1, "positive anchor: the light table edits stay on a phone");
        cut.FindAll("[data-testid='document-table-table-properties']").Should().HaveCount(1, "the table properties lead to the short table sheet on a phone");
    }

    // ── L3: the signing field is hidden on a phone even when a host configured signer roles ──────────

    [Fact]
    public async Task InsertSigningField_WithSignerRoles_IsATabletCommandOnly()
    {
        static void Roles(ComponentParameterCollectionBuilder<TmDocumentEditor> p) => p.Add(c => c.SigningRoles, [new Tempo.Blazor.Abstractions.Models.SigningSubmitterRole { Name = "Signer" }]);
        var phone = await RegistryOfAsync(RenderEditor(TmLayoutMode.Mobile, Roles));
        var tablet = await RegistryOfAsync(RenderEditor(TmLayoutMode.Tablet, Roles));

        tablet.GetState("insertSigningField")!.IsVisible.Should().BeTrue("positive anchor: a tablet with signer roles offers it");
        phone.GetState("insertSigningField")!.IsVisible.Should().BeFalse();
        phone.GetState("insertSigningField")!.IsEnabled.Should().BeFalse();
    }

    // ── the selection toolbar of a phone (fix round) ───────────────────────

    private static WysiwygMiniToolbarRequest TextRequest(bool inTable) => new()
    {
        IsVisible = true,
        Reason = "canvas-range-selection",
        Left = 40, Top = 200, Width = 220, Height = 40,
        Selection = new WysiwygSelectionSnapshot
        {
            IsCollapsed = false,
            AnchorBlockId = "p1", FocusBlockId = "p1", AnchorOffset = 0, FocusOffset = 3,
            Region = inTable ? "TableCell" : "Body",
            ActiveTableCellId = inTable ? "cell-1" : null,
        }
    };

    private static Task NotifyMiniToolbarAsync(IRenderedComponent<TmDocumentEditor> cut, WysiwygMiniToolbarRequest request)
    {
        var host = cut.FindComponent<TmDocumentCanvasEngineHost>();
        var json = JsonSerializer.Serialize(request, DocumentEditorJson.Options);
        return cut.InvokeAsync(() => host.Instance.OnCanvasMiniToolbarChanged(json));
    }

    private static string[] MiniToolbarControls(IRenderedComponent<TmDocumentEditor> cut)
        => cut.FindAll("[data-testid='document-mini-toolbar'] > :is(button, select, div, span)")
            .Select(e => e.GetAttribute("data-testid") ?? e.GetAttribute("role") ?? e.TagName).ToArray();

    [Fact]
    public async Task TextMiniToolbar_OnAPhone_InATableCell_StartsWithTheRowAndColumnActions_AndDropsWhatTheRibbonHas()
    {
        var cut = RenderEditor(TmLayoutMode.Mobile);
        await NotifyMiniToolbarAsync(cut, TextRequest(inTable: true));

        cut.WaitForAssertion(() => cut.Find("[data-testid='document-mini-toolbar']").GetAttribute("data-docked").Should().Be("true"));
        var controls = MiniToolbarControls(cut);
        controls.Take(5).Should().Equal("document-mini-table-row-after", "document-mini-table-column-after", "document-mini-table-delete-row", "document-mini-table-delete-column", "separator");
        controls.Should().Contain(["document-mini-bold", "document-mini-italic", "document-mini-underline", "document-mini-link", "document-mini-comment"]);
        controls.Should().NotContain(["document-mini-strikethrough", "document-mini-font-size", "document-mini-text-color", "document-mini-highlight", "document-mini-clear-formatting"],
            "they stay in the ribbon; a toolbar of fourteen controls scrolls the table actions out of reach");
        cut.Find("[data-testid='document-mini-toolbar']").HasAttribute("style").Should().BeFalse("a phone docks the toolbar: no floating position");
    }

    [Fact]
    public async Task TextMiniToolbar_OnATablet_KeepsTheFullToolbar_WithTheTableActionsLast()
    {
        var cut = RenderEditor(TmLayoutMode.Tablet);
        await NotifyMiniToolbarAsync(cut, TextRequest(inTable: true));

        cut.WaitForAssertion(() => cut.Find("[data-testid='document-mini-toolbar']").Should().NotBeNull());
        var controls = MiniToolbarControls(cut);
        controls.Should().Contain(["document-mini-strikethrough", "document-mini-font-size", "document-mini-clear-formatting"]);
        controls.Last().Should().Be("document-mini-table-delete-column");
        cut.Find("[data-testid='document-mini-toolbar']").HasAttribute("data-docked").Should().BeFalse();
    }

    [Fact]
    public async Task MiniToolbars_OnAPhone_GiveWayToASheet_AndComeBackWhenItCloses()
    {
        var cut = RenderEditor(TmLayoutMode.Mobile);
        await NotifyMiniToolbarAsync(cut, TextRequest(inTable: false));
        cut.WaitForAssertion(() => cut.Find("[data-testid='document-mini-toolbar']").Should().NotBeNull());

        cut.Find("[data-testid='document-header-search']").Click();
        cut.WaitForAssertion(() => cut.Find("[data-testid='document-find-panel']").Should().NotBeNull());
        cut.FindAll("[data-testid='document-mini-toolbar']").Should().BeEmpty("a sheet covers the page: the floating toolbar must not stay behind its scrim");

        await cut.InvokeAsync(() => typeof(TmDocumentEditor).GetMethod("CloseFindPanelAsync", Instance)?.Invoke(cut.Instance, null) as Task ?? Task.CompletedTask);
        cut.Render();
        cut.WaitForAssertion(() => cut.FindAll("[data-testid='document-find-panel']").Should().BeEmpty());
        cut.FindAll("[data-testid='document-mini-toolbar']").Should().HaveCount(1, "the selection was kept: the toolbar returns");
    }

    [Fact]
    public async Task ImageMiniToolbar_OnAPhone_NamesTheChosenWrapping()
    {
        var cut = RenderEditor(TmLayoutMode.Mobile);
        await SelectImageWithMiniToolbarAsync(cut, "square");

        cut.WaitForAssertion(() => cut.Find("[data-testid='document-image-wrap-square'] .tm-document-image-wrap-panel__btn-label").TextContent.Should().NotBeNullOrWhiteSpace());
        cut.FindAll("[data-testid='document-image-wrap-inline'] .tm-document-image-wrap-panel__btn-label").Should().BeEmpty("only the pressed mode shows its name");
        cut.Find("[data-testid='document-mini-toolbar']").GetAttribute("data-docked").Should().Be("true");
    }

    // ── the zoom pill of a phone (fix round) ───────────────────────────────

    [Fact]
    public void ZoomPill_IsOnAPhoneOnly()
    {
        RenderEditor(TmLayoutMode.Mobile).FindAll("[data-testid='document-zoom-pill-button']").Should().HaveCount(1);
        RenderEditor(TmLayoutMode.Tablet).FindAll("[data-testid='document-zoom-pill-button']").Should().BeEmpty("a tablet has the status bar's zoom");
        RenderEditor(TmLayoutMode.Desktop).FindAll("[data-testid='document-zoom-pill-button']").Should().BeEmpty();
    }

    [Fact]
    public void ZoomPill_OffersReflow_FitPage_FitTextColumn_And100Percent()
    {
        var cut = RenderEditor(TmLayoutMode.Mobile);

        cut.Find("[data-testid='document-zoom-pill-button']").Click();

        cut.WaitForAssertion(() => cut.FindAll(".tm-document-zoom-pill__item").Select(b => b.TextContent.Trim())
            .Should().Equal("Fit text to screen", "Fit page", "Fit text column", "100%"));
    }

    private static async Task PushZoomAsync(IRenderedComponent<TmDocumentEditor> cut, int percent, string preset, string autoFit)
    {
        var formatting = new TmDocumentCanvasEngineHost.CanvasEngineFormattingState { ZoomPercent = percent, ZoomPreset = preset, ZoomAutoFit = autoFit };
        var host = cut.FindComponent<TmDocumentCanvasEngineHost>();
        var json = JsonSerializer.Serialize(new { UiState = new TmDocumentCanvasEngineHost.CanvasEngineUiState { Formatting = formatting } }, DocumentEditorJson.Options);
        await cut.InvokeAsync(() => host.Instance.OnCanvasViewChanged(json));
    }

    private static string?[] PillChecked(IRenderedComponent<TmDocumentEditor> cut)
    {
        cut.Find("[data-testid='document-zoom-pill-button']").Click();
        cut.WaitForAssertion(() => cut.FindAll(".tm-document-zoom-pill__item").Should().HaveCount(4));
        return cut.FindAll(".tm-document-zoom-pill__item").Select(item => item.GetAttribute("aria-checked")).ToArray();
    }

    [Fact]
    public async Task ZoomPill_PressesFitPage_WhileTheAutomaticFitIsOn()
    {
        var cut = RenderEditor(TmLayoutMode.Mobile);
        await PushZoomAsync(cut, 41, "fitWidth", "narrow");

        PillChecked(cut).Should().Equal("false", "true", "false", "false");
    }

    [Fact]
    public async Task ZoomPill_Presses100_AtOneHundredPercentAsAReadersZoom()
    {
        var cut = RenderEditor(TmLayoutMode.Mobile);
        await PushZoomAsync(cut, 100, "custom", "off");

        PillChecked(cut).Should().Equal("false", "false", "false", "true");
    }

    [Fact]
    public async Task ZoomPill_PressesFitTextColumn_UntilTheReaderZoomsAgain()
    {
        var cut = RenderEditor(TmLayoutMode.Mobile);
        // The engine answers the command (and every pull after it) with the percent the text column landed on.
        SetDocumentCanvasFormattingStateJson("""{"ZoomPercent":57,"ZoomPreset":"custom","ZoomAutoFit":"off"}""");
        cut.Find("[data-testid='document-zoom-pill-button']").Click();
        cut.WaitForAssertion(() => cut.Find("[data-testid='document-zoom-pill-fit-text']").Should().NotBeNull());
        cut.Find("[data-testid='document-zoom-pill-fit-text']").Click();

        // the engine answers with the percent the text column landed on
        await PushZoomAsync(cut, 57, "custom", "off");
        PillChecked(cut).Should().Equal("false", "false", "true", "false");

        // a pinch to another scale drops the entry; nothing is pressed
        await PushZoomAsync(cut, 83, "custom", "off");
        cut.Find("[data-testid='document-zoom-pill-button']").Click();
        cut.FindAll(".tm-document-zoom-pill__item").Count.Should().Be(0, "the click closed the open menu");
        PillChecked(cut).Should().Equal("false", "false", "false", "false");
    }

    [Fact]
    public async Task ZoomPill_ATextColumnThatLandedOnTheOldPercent_IsNotRemembered_SoChoosing100PressesOnly100()
    {
        // The first report after the command carries the percent the page already had (the engine had not moved yet): that is no result of the command.
        var cut = RenderEditor(TmLayoutMode.Mobile);
        cut.Find("[data-testid='document-zoom-pill-button']").Click();
        cut.WaitForAssertion(() => cut.Find("[data-testid='document-zoom-pill-fit-text']").Should().NotBeNull());
        cut.Find("[data-testid='document-zoom-pill-fit-text']").Click();

        await PushZoomAsync(cut, 100, "custom", "off");
        cut.Find("[data-testid='document-zoom-pill-button']").Click();
        cut.WaitForAssertion(() => cut.Find("[data-testid='document-zoom-pill-100']").Should().NotBeNull());
        cut.Find("[data-testid='document-zoom-pill-100']").Click();
        await PushZoomAsync(cut, 100, "custom", "off");

        PillChecked(cut).Should().Equal("false", "false", "false", "true");
    }

    [Fact]
    public async Task ZoomPill_ATextColumn_IsForgotten_ByEveryOtherZoomCommand()
    {
        var cut = RenderEditor(TmLayoutMode.Mobile);
        SetDocumentCanvasFormattingStateJson("""{"ZoomPercent":57,"ZoomPreset":"custom","ZoomAutoFit":"off"}""");
        cut.Find("[data-testid='document-zoom-pill-button']").Click();
        cut.WaitForAssertion(() => cut.Find("[data-testid='document-zoom-pill-fit-text']").Should().NotBeNull());
        cut.Find("[data-testid='document-zoom-pill-fit-text']").Click();
        await PushZoomAsync(cut, 57, "custom", "off");
        PillChecked(cut).Should().Equal("false", "false", "true", "false");
        cut.Find("[data-testid='document-zoom-pill-button']").Click();

        // the status bar's own percent step, then a report that happens to land on 57 again: the text column is not what the reader chose
        await cut.InvokeAsync(() => (Task)typeof(TmDocumentEditor).GetMethod("SetZoomPercentAsync", Instance)!.Invoke(cut.Instance, [80])!);
        await PushZoomAsync(cut, 57, "custom", "off");

        PillChecked(cut).Should().Equal("false", "false", "false", "false");
    }

    [Fact]
    public async Task ZoomPill_GivesWayToASheet()
    {
        var cut = RenderEditor(TmLayoutMode.Mobile);
        cut.Find("[data-testid='document-header-search']").Click();
        cut.WaitForAssertion(() => cut.Find("[data-testid='document-find-panel']").Should().NotBeNull());

        cut.FindAll("[data-testid='document-zoom-pill-button']").Should().BeEmpty();
        await Task.CompletedTask;
    }

    // ── the documentation is the same table ────────────────────────────────

    [Fact]
    public void Documentation_NamesEveryTabletOnlyEntryPoint_UnderPhoneSurface()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "TempoBlazor.slnx")))
        {
            root = root.Parent;
        }

        root.Should().NotBeNull();
        var doc = File.ReadAllText(Path.Combine(root!.FullName, "docs", "document-editor-tablet-mobile.md"));
        var section = doc[doc.IndexOf("## Phone surface", StringComparison.Ordinal)..];
        section.Should().NotBeEmpty();

        foreach (var name in TabletOnlyRegistryCommands.Concat(TabletOnlyTabs).Concat(["document-table-cell-properties", "ShortSet"]))
        {
            section.Should().Contain(name, $"the Phone surface table of the documentation names {name}");
        }
    }
}
