using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Tempo.Blazor.Components.DocumentEditor;
using Tempo.Blazor.Components.DocumentEditor.Clipboard;
using Tempo.Blazor.Components.DocumentEditor.Registry;
using Tempo.Blazor.Components.Toolbar;
using Tempo.Blazor.DocumentEditor.Models;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

public sealed class DocumentEditorPhase21AccessibilityTests : LocalizationTestBase
{
    [Fact]
    public void Toolbar_ExposesGroupAndTabSemantics()
    {
        var cut = Render<TmDocumentEditorToolbar>();

        var toolbar = cut.Find("[data-testid='document-toolbar']");
        toolbar.GetAttribute("role").Should().Be(
            "group",
            "šipky v téhle liště obsluhují ribbon tablist, ne roving toolbaru");
        toolbar.GetAttribute("aria-label").Should().NotBeNullOrWhiteSpace();

        var tablist = cut.Find("[role='tablist']");
        tablist.GetAttribute("aria-label").Should().NotBeNullOrWhiteSpace();
        cut.FindAll("[role='tab']").Should().NotBeEmpty();
    }

    [Fact]
    public async Task OverflowMenu_IsTheCoreMoreMenu_WithMenuSemanticsGroupsAndCheckableToggles()
    {
        var cut = Render<TmDocumentEditorToolbar>(parameters => parameters
            .Add(p => p.BoldState, WysiwygFormattingValue.Active));
        // Nothing fits: every collapsible ribbon command moves into the core "More" menu.
        await cut.InvokeAsync(() => cut.FindComponent<TmToolbar>().Instance.OnFitChanged(0));

        cut.Find("[data-testid='document-ribbon-toolbar'] .tm-toolbar-more").Click();

        var menu = cut.Find("[role='menu']");
        menu.GetAttribute("aria-label").Should().NotBeNullOrWhiteSpace();
        menu.QuerySelectorAll("[role='group']").Should().NotBeEmpty("the collapsed members keep their TmToolbarGroup as a labelled section");
        var bold = menu.QuerySelector("[role='menuitemcheckbox'][data-menu-testid='document-bold'], [role='menuitemcheckbox'][data-testid='document-bold']");
        bold.Should().NotBeNull("a pressed toggle keeps its state in More");
        bold!.GetAttribute("aria-checked").Should().Be("true");
        menu.QuerySelectorAll("[role='menuitem'], [role='menuitemcheckbox']").Count(item => item.GetAttribute("tabindex") == "0")
            .Should().BeLessThanOrEqualTo(1, "the core menu owns the roving tab stop");
    }

    [Fact]
    public async Task CommandPalette_ExposesDialogListboxAndKeyboardSelection()
    {
        string? executed = null;
        var closed = false;
        var cut = Render<TmDocumentCommandPalette>(parameters => parameters
            .Add(p => p.IsOpen, true)
            .Add(p => p.Commands, CommandStates())
            .Add(p => p.OnExecuteCommand, EventCallback.Factory.Create<string>(this, value => executed = value))
            .Add(p => p.OnClose, EventCallback.Factory.Create(this, () => closed = true)));

        // The palette is the core TmCommandPalette: a named dialog scope with the WAI-ARIA combobox pattern - the search input is the one
        // tab stop and names the highlighted option through aria-activedescendant.
        cut.Find("[role='dialog']").GetAttribute("aria-label").Should().NotBeNullOrWhiteSpace();
        var combobox = cut.Find("[data-testid='document-command-palette-search']");
        combobox.GetAttribute("role").Should().Be("combobox");
        combobox.GetAttribute("aria-activedescendant").Should().NotBeNullOrWhiteSpace();
        var options = cut.FindAll("[role='option']");
        options.Should().HaveCount(2);
        options[0].GetAttribute("aria-selected").Should().Be("true");

        var search = cut.Find("[data-testid='document-command-palette-search']");
        await search.KeyDownAsync(new KeyboardEventArgs { Key = "ArrowDown" });
        cut.FindAll("[role='option']")[1].GetAttribute("aria-selected").Should().Be("true");

        await search.KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });
        executed.Should().Be("italic");

        await search.KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });
        closed.Should().BeTrue();
    }

    [Fact]
    public void ImageInspector_IsANamedSectionWhenStandingAlone_AndExposesLabelsAndLiveWarning()
    {
        var cut = Render<TmDocumentImageInspector>(parameters => parameters
            .Add(p => p.Image, new ImageBlockContent { Source = DocumentImageSource.Url, Url = "https://example.test/evidence.png" })
            .Add(p => p.UrlChanged, _ => { })
            .Add(p => p.AltTextChanged, _ => { })
            .Add(p => p.WrapModeChanged, _ => { })
            .Add(p => p.AlignmentChanged, _ => { }));

        var inspector = cut.Find("[data-testid='document-image-inspector']");
        // Phase 39: no explicit role. Standing alone (ShowHeader) the <section> is named, which makes it the region landmark; hosted in the side panel it is an unnamed box
        // (the side panel is the landmark, and a second one inside it is an axe finding).
        inspector.HasAttribute("role").Should().BeFalse();
        inspector.GetAttribute("aria-label").Should().NotBeNullOrWhiteSpace();

        cut.Find("[data-testid='document-image-inspector-alt']").ParentElement!.TextContent.Should().Contain("Alt");
        cut.Find("[data-testid='document-image-inspector-link']").ParentElement!.TextContent.ToLowerInvariant().Should().Contain("url");
        cut.Find("[data-testid='document-image-inspector-alt-warning']").GetAttribute("role").Should().Be("status");
        // Phase 29 (DE-IMAGE-TILES-RADIOGROUP): a single choice is a radiogroup named by its visible label, not a group of toggle buttons.
        var groups = cut.FindAll("[role='radiogroup']");
        groups.Should().HaveCountGreaterThanOrEqualTo(2, "the wrap modes and the alignment are radio groups; each carries an accessible name");
        groups.Should().OnlyContain(group => !string.IsNullOrWhiteSpace(group.GetAttribute("aria-labelledby")));
        cut.FindAll("[data-wrap-mode], [data-testid^='document-image-inspector-align-']").Should().OnlyContain(radio => radio.GetAttribute("aria-pressed") == null);
    }

    [Fact]
    public void TableAndCellProperties_ExposeRegionsGroupsAndInputLabels()
    {
        var table = Render<TmDocumentTablePropertiesPanel>(parameters => parameters
            .Add(p => p.Layout, new TableLayoutContent()));

        table.Find("[data-testid='document-table-properties-panel']").GetAttribute("role").Should().Be("region");
        table.Find("[data-testid='document-table-properties-panel']").GetAttribute("aria-label").Should().NotBeNullOrWhiteSpace();
        table.Find("[role='radiogroup']").GetAttribute("aria-labelledby").Should().NotBeNullOrWhiteSpace();
        table.Find("[data-testid='document-table-properties-width']").ParentElement!.TextContent.Should().Contain("width");
        table.Find("[data-testid='document-table-properties-border']").ParentElement!.TextContent.Should().Contain("border");

        var cell = Render<TmDocumentCellPropertiesPanel>(parameters => parameters
            .Add(p => p.Cell, new TableCellContent()));

        cell.Find("[data-testid='document-cell-properties-panel']").GetAttribute("role").Should().Be("region");
        cell.Find("[role='radiogroup']").GetAttribute("aria-labelledby").Should().NotBeNullOrWhiteSpace();
        cell.Find("[data-testid='document-cell-properties-background']").ParentElement!.TextContent.Should().Contain("background");
        cell.Find("[data-testid='document-cell-properties-padding']").ParentElement!.TextContent.Should().Contain("padding");
    }

    [Fact]
    public void TableAndCellProperties_Segments_RenderAriaCheckedAsStateStrings()
    {
        // Fáze 4h (plan b75365fb): an ARIA state attribute carries the strings "true"/"false"; a bool comparison renders the invalid empty value on the checked segment and
        // drops the attribute on the rest. Phase 26: the single-choice segments are radios of a radio group, so the state is aria-checked.
        var table = Render<TmDocumentTablePropertiesPanel>(parameters => parameters
            .Add(p => p.Layout, new TableLayoutContent { Alignment = TableHorizontalAlignment.Center }));

        table.FindAll(".tm-document-table-properties__segment")
            .Select(b => b.GetAttribute("aria-checked"))
            .Should().Equal(new[] { "false", "true", "false" }, "the Center segment is checked");

        var cell = Render<TmDocumentCellPropertiesPanel>(parameters => parameters
            .Add(p => p.Cell, new TableCellContent { VerticalAlignment = TableCellVerticalAlignment.Bottom }));

        cell.FindAll("[data-testid^='document-cell-properties-valign-']")
            .Select(b => b.GetAttribute("aria-checked"))
            .Should().Equal(new[] { "false", "false", "true" }, "the Bottom segment is checked");
    }

    [Fact]
    public void GridPickerPasteReportAutocompleteAndLiveRegion_ExposeAccessibleStatusRoles()
    {
        var grid = Render<TmDocumentTableGridPicker>();
        grid.Find("[data-testid='document-table-grid-picker']").GetAttribute("role").Should().Be("grid");
        grid.FindAll("[role='gridcell']").Should().HaveCount(100);
        grid.Find(".tm-document-table-grid-picker__dims").GetAttribute("aria-live").Should().Be("polite");

        var report = Render<TmDocumentPasteReport>(parameters => parameters
            .Add(p => p.Warnings, [new DocumentClipboardWarning { Code = "unsafe-link-removed", Message = "Link removed" }]));
        report.Find("[data-testid='document-paste-report']").GetAttribute("role").Should().Be("status");
        report.Find("[data-testid='document-paste-report']").GetAttribute("aria-live").Should().Be("polite");
        report.Find("[data-testid='document-paste-report-close']").GetAttribute("aria-label").Should().NotBeNullOrWhiteSpace();

        var autocomplete = Render<TmDocumentAutocompleteMenu>(parameters => parameters
            .Add(p => p.IsVisible, true)
            .Add(p => p.Items, AutocompleteItems())
            .Add(p => p.HighlightedIndex, 0));
        autocomplete.Find("[data-testid='document-autocomplete-menu']").GetAttribute("role").Should().Be("listbox");
        autocomplete.Find("[data-testid='document-autocomplete-menu']").GetAttribute("aria-busy").Should().Be("false");
        autocomplete.FindAll("[role='option']").Should().HaveCount(2);

        var live = Render<TmDocumentEditorLiveRegion>(parameters => parameters
            .Add(p => p.Message, "Saved")
            .Add(p => p.AriaLive, "assertive"));
        live.Find("[data-testid='document-editor-live-region']").GetAttribute("role").Should().Be("status");
        live.Find("[data-testid='document-editor-live-region']").GetAttribute("aria-live").Should().Be("assertive");
        live.Find("[data-testid='document-editor-live-region']").GetAttribute("aria-atomic").Should().Be("true");
    }

    private static Dictionary<string, DocumentEditorCommandState> CommandStates() =>
        new()
        {
            ["bold"] = new DocumentEditorCommandState
            {
                Name = "bold",
                IsEnabled = true,
                IsVisible = true,
                DescriptionKey = "TmDocumentEditor_Bold",
                Category = "Home"
            },
            ["italic"] = new DocumentEditorCommandState
            {
                Name = "italic",
                IsEnabled = true,
                IsVisible = true,
                DescriptionKey = "TmDocumentEditor_Italic",
                Category = "Home"
            }
        };

    private static IReadOnlyList<DocumentAutocompleteItem> AutocompleteItems() =>
    [
        new() { Id = "client.name", Label = "Client name", Kind = DocumentAutocompleteKind.Token },
        new() { Id = "alex", Label = "Alex Johnson", Kind = DocumentAutocompleteKind.Mention }
    ];
}
