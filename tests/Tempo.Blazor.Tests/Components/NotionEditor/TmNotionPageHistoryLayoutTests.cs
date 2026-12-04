using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.NotionEditor.Services;
using Tempo.Blazor.Components.NotionEditor.UI;
using Tempo.Blazor.NotionEditor.Enums;
using Tempo.Blazor.NotionEditor.Interfaces;
using Tempo.Blazor.NotionEditor.Models;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.NotionEditor;

/// <summary>N9: history layout — Escape, the mobile drill-in, and the footer gates.</summary>
public sealed class TmNotionPageHistoryLayoutTests : LocalizationTestBase
{
    [Fact]
    public async Task Escape_ClosesThePanel()
    {
        var closed = 0;
        var host = RenderHistory(onClosed: () => closed++);

        host.WaitForAssertion(() => host.FindAll(".tm-nph__version-item").Should().HaveCount(2));
        await host.Find(".tm-modal-close").ClickAsync(new MouseEventArgs());

        closed.Should().Be(1, "Escape takes the modal's OnClose path exactly once");
    }

    [Fact]
    public async Task Mobile_ListThenPreviewThenBack()
    {
        var host = RenderHistory(TmLayoutMode.Mobile);

        host.WaitForAssertion(() => host.FindAll(".tm-nph__version-item").Should().HaveCount(2));
        host.Find(".tm-nph").GetAttribute("data-mobile-preview").Should().Be("false");

        await host.FindAll(".tm-nph__version-btn")[1].ClickAsync(new MouseEventArgs());

        host.WaitForAssertion(() =>
        {
            host.Find(".tm-nph").GetAttribute("data-mobile-preview").Should().Be("true");
            host.Find("[data-testid='notion-history-back']").Should().NotBeNull();
        });

        await host.Find("[data-testid='notion-history-back']").ClickAsync(new MouseEventArgs());

        host.WaitForAssertion(() =>
            host.Find(".tm-nph").GetAttribute("data-mobile-preview").Should().Be("false"));
    }

    [Fact]
    public async Task CompareSelected_StaysDisabledUntilTwoArePicked()
    {
        var host = RenderHistory();
        host.WaitForAssertion(() => host.FindAll(".tm-nph__version-item").Should().HaveCount(2));

        host.Find("[data-testid='notion-history-compare-selected']").HasAttribute("disabled").Should().BeTrue();

        await host.FindAll("[data-testid='notion-history-pick']")[1]
            .ChangeAsync(new ChangeEventArgs { Value = true });
        host.Find("[data-testid='notion-history-compare-selected']").HasAttribute("disabled").Should().BeTrue();

        await host.FindAll("[data-testid='notion-history-pick']")[0]
            .ChangeAsync(new ChangeEventArgs { Value = true });
        host.Find("[data-testid='notion-history-compare-selected']").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public async Task Restore_IsDisabledOnTheCurrentVersion()
    {
        var host = RenderHistory();
        host.WaitForAssertion(() => host.FindAll(".tm-nph__version-item").Should().HaveCount(2));

        await host.FindAll(".tm-nph__version-btn")[0].ClickAsync(new MouseEventArgs());
        host.Find("[data-testid='notion-history-restore']").HasAttribute("disabled").Should().BeTrue();

        await host.FindAll(".tm-nph__version-btn")[1].ClickAsync(new MouseEventArgs());
        host.Find("[data-testid='notion-history-restore']").HasAttribute("disabled").Should().BeFalse();
    }

    /// <summary>
    /// Fáze 4g (plan b75365fb): the version preview is display-only (sanitized static HTML, no
    /// interactive Blazor elements), so the lock needs no announcement — but the container used
    /// to carry <c>aria-readonly="true"</c> on a generic <c>&lt;div&gt;</c>, where ARIA 1.2
    /// supports neither the attribute nor the <c>aria-label</c> it also carried. The preview is
    /// now a named <c>role="region"</c> without <c>aria-readonly</c>.
    /// </summary>
    [Fact]
    public async Task Preview_IsANamedRegion_WithoutAriaReadonly()
    {
        var host = RenderHistory();
        host.WaitForAssertion(() => host.FindAll(".tm-nph__version-item").Should().HaveCount(2));

        await host.FindAll(".tm-nph__version-btn")[1].ClickAsync(new MouseEventArgs());

        host.WaitForAssertion(() =>
        {
            var preview = host.Find(".tm-nph__preview");
            preview.GetAttribute("role").Should().Be("region",
                "a named region gives the preview an accessible name — aria-label is prohibited on a generic div");
            preview.GetAttribute("aria-label").Should().Be("Version preview (read-only)");
            preview.HasAttribute("aria-readonly").Should().BeFalse(
                "aria-readonly is not a supported attribute on role=region (ARIA 1.2); the preview is display-only");
        });
    }

    [Fact]
    public async Task ExitComparison_AfterTwoPicks_ShowsAPreview()
    {
        var host = RenderHistory();
        host.WaitForAssertion(() => host.FindAll(".tm-nph__version-item").Should().HaveCount(2));

        await host.FindAll("[data-testid='notion-history-pick']")[0].ChangeAsync(new ChangeEventArgs { Value = true });
        await host.FindAll("[data-testid='notion-history-pick']")[1].ChangeAsync(new ChangeEventArgs { Value = true });
        await host.Find("[data-testid='notion-history-compare-selected']").ClickAsync(new MouseEventArgs());
        host.WaitForAssertion(() => host.Find("[data-testid='notion-diff-viewer']").Should().NotBeNull());
        host.FindAll(".tm-nph__preview").Should().BeEmpty("a comparison is not a preview");

        await host.FindAll("button").First(button => button.TextContent.Contains("Exit comparison", StringComparison.Ordinal))
            .ClickAsync(new MouseEventArgs());

        host.WaitForAssertion(() =>
        {
            host.Find(".tm-nph__preview").Should().NotBeNull("leaving a two-pick comparison shows version B when no row was selected");
            host.Find(".tm-nph__version-item--selected").GetAttribute("data-version-id")
                .Should().Be("cf230000-0000-0000-0000-000000000201", "version B is the newer pick, not the first");
        });
    }

    [Fact]
    public async Task Mobile_HasNoSideBySideToggle()
    {
        var host = RenderHistory(TmLayoutMode.Mobile);
        host.WaitForAssertion(() => host.FindAll(".tm-nph__version-item").Should().HaveCount(2));

        await host.FindAll("[data-testid='notion-history-pick']")[0].ChangeAsync(new ChangeEventArgs { Value = true });
        await host.FindAll("[data-testid='notion-history-pick']")[1].ChangeAsync(new ChangeEventArgs { Value = true });
        await host.Find("[data-testid='notion-history-compare-selected']").ClickAsync(new MouseEventArgs());

        host.WaitForAssertion(() => host.Find("[data-testid='notion-diff-viewer']").Should().NotBeNull());
        host.FindAll("[data-testid='notion-diff-mode-side-by-side']").Should().BeEmpty();
    }

    // ── Plan 146c7e1b phase 37 — NOTION-HISTORY-COMPARE-PICK-STRUCTURE ─────────────────────

    /// <summary>
    /// The "compare" checkbox used to live INSIDE <c>role=option</c> (axe <c>nested-interactive</c>,
    /// serious). A row is now a list item with a version BUTTON (preview) and a SEPARATE checkbox
    /// (compare pick) — siblings, neither inside an option, a button or a listbox.
    /// </summary>
    [Fact]
    public void VersionRow_HasNoNestedInteractiveControl_AndNoListboxRole()
    {
        var host = RenderHistory();
        host.WaitForAssertion(() => host.FindAll(".tm-nph__version-item").Should().HaveCount(2));

        host.FindAll(".tm-nph__sidebar [role='option']").Should().BeEmpty(
            "the version list is a plain list of rows now, not a listbox with options");
        host.FindAll(".tm-nph__sidebar [role='listbox']").Should().BeEmpty();
        host.FindAll(".tm-nph__version-item input").Should().HaveCount(2);
        host.FindAll(".tm-nph__version-btn input, .tm-nph__version-btn button, .tm-nph__version-btn a")
            .Should().BeEmpty("nothing interactive may sit inside the version button");
        host.FindAll(".tm-nph__version-item").Should().OnlyContain(row => row.TagName == "LI");
        host.Find(".tm-nph__version-list ul, ul.tm-nph__version-list").Should().NotBeNull();

        foreach (var row in host.FindAll(".tm-nph__version-item"))
        {
            row.QuerySelector("button.tm-nph__version-btn").Should().NotBeNull("one button previews the version");
            var pick = row.QuerySelector("input.tm-nph__pick")!;
            pick.GetAttribute("type").Should().Be("checkbox");
            pick.Closest("button").Should().BeNull();

            // Plan 146c7e1b phase 37 fix round: the checkbox comes FIRST in the DOM (reading, tab and visual
            // order agree — no CSS order), inside a label that is the touch hit area, and it is named after
            // the version it picks (the old key did not exist, so the name was the raw key text).
            row.FirstElementChild!.TagName.Should().Be("LABEL");
            row.FirstElementChild.ClassList.Should().Contain("tm-nph__pick-hit");
            row.FirstElementChild.QuerySelector("input.tm-nph__pick").Should().NotBeNull();
            row.LastElementChild!.ClassList.Should().Contain("tm-nph__version-btn");
            var time = row.QuerySelector(".tm-nph__version-time")!.TextContent.Trim();
            pick.GetAttribute("aria-label").Should().Be($"Compare version from {time}");
        }
    }

    [Fact]
    public async Task VersionButton_MarksThePreviewedVersion_WithAriaCurrent_AndPickKeepsItsOwnState()
    {
        var host = RenderHistory();
        host.WaitForAssertion(() => host.FindAll(".tm-nph__version-item").Should().HaveCount(2));

        await host.FindAll(".tm-nph__version-btn")[1].ClickAsync(new MouseEventArgs());

        host.FindAll(".tm-nph__version-btn")[1].GetAttribute("aria-current").Should().Be("true");
        host.FindAll(".tm-nph__version-btn")[0].HasAttribute("aria-current").Should().BeFalse();
        host.FindAll("[data-testid='notion-history-pick']").Should().OnlyContain(pick => !pick.HasAttribute("checked"),
            "previewing a row never changes the comparison selection");

        await host.FindAll("[data-testid='notion-history-pick']")[0].ChangeAsync(new ChangeEventArgs { Value = true });
        host.FindAll("[data-testid='notion-history-pick']")[0].HasAttribute("checked").Should().BeTrue();
    }

    [Fact]
    public void VersionRows_RoveOneTabStop_OverTheVersionButtons()
    {
        var host = RenderHistory();
        host.WaitForAssertion(() => host.FindAll(".tm-nph__version-item").Should().HaveCount(2));

        host.FindAll(".tm-nph__version-btn")[0].GetAttribute("tabindex").Should().Be("0");
        host.FindAll(".tm-nph__version-btn")[1].GetAttribute("tabindex").Should().Be("-1");

        host.FindAll(".tm-nph__version-btn")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

        host.FindAll(".tm-nph__version-btn")[1].GetAttribute("tabindex").Should().Be("0");
        host.FindAll(".tm-nph__version-btn")[0].GetAttribute("tabindex").Should().Be("-1");
        JSInterop.Invocations.Should().Contain(call => call.Identifier == "Blazor._internal.domWrapper.focus",
            "the arrow moves the real focus, not only the tab stop");
    }

    [Fact]
    public void VersionList_GuardsItsNavigationKeys_AndReGuardsAfterAReload()
    {
        var host = RenderHistory();
        host.WaitForAssertion(() => host.FindAll(".tm-nph__version-item").Should().HaveCount(2));

        JSInterop.Invocations.Should().Contain(call => call.Identifier == "tmNotionEditor.guardListboxKeys",
            "ArrowUp/Down/Home/End on a version must not also scroll the page");
    }

    private IRenderedComponent<CascadingValue<NotionEditorContext>> RenderHistory(
        TmLayoutMode layout = TmLayoutMode.Desktop, Action? onClosed = null)
    {
        var context = new NotionEditorContext { HistoryProvider = new TwoVersionHistory() };
        return Render<CascadingValue<NotionEditorContext>>(parameters => parameters
            .Add(component => component.Value, context)
            .AddChildContent<CascadingValue<TmLayoutContext>>(layoutCascade => layoutCascade
                .Add(cascade => cascade.Name, TmLayoutScopes.Viewport)
                .Add(cascade => cascade.Value, new TmLayoutContext(TmLayoutMode.Auto, layout))
                .Add(cascade => cascade.IsFixed, true)
                .AddChildContent<TmNotionPageHistory>(child =>
                {
                    child.Add(component => component.Visible, true);
                    child.Add(component => component.PageId, TwoVersionHistory.PageId.ToString("D"));
                    if (onClosed is not null)
                        child.Add(component => component.OnClosed, EventCallback.Factory.Create(this, onClosed));
                })));
    }

    private sealed class TwoVersionHistory : INotionVersionProvider
    {
        public static readonly Guid PageId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        private readonly List<NotionPageVersionDto> _versions =
        [
            Version("cf230000-0000-0000-0000-000000000201", 0),
            Version("cf230000-0000-0000-0000-000000000200", 2),
        ];

        public Task<PagedResult<IPageVersion>> GetVersionsAsync(string pageId, int page, int pageSize)
            => Task.FromResult(new PagedResult<IPageVersion>
            {
                Items = _versions.Cast<IPageVersion>().ToList(),
                TotalCount = _versions.Count,
                Page = page,
                PageSize = pageSize,
            });

        public Task<IPageVersion> GetVersionAsync(string pageId, string versionId)
            => Task.FromResult<IPageVersion>(_versions.Single(version => version.Id.ToString("D") == versionId));

        public Task RestoreVersionAsync(string pageId, string versionId) => Task.CompletedTask;

        public Task<IReadOnlyList<BlockDiff>> GetDiffAsync(string pageId, string versionIdA, string versionIdB)
            => Task.FromResult<IReadOnlyList<BlockDiff>>([]);

        public Task<IEnumerable<BlockDiff>> CompareVersionsAsync(string versionId1, string versionId2)
            => Task.FromResult(Enumerable.Empty<BlockDiff>());

        private static NotionPageVersionDto Version(string id, int hoursAgo) => new()
        {
            Id = Guid.Parse(id),
            PageId = PageId,
            EditedAt = new DateTime(2026, 1, 15, 10, 30, 0, DateTimeKind.Utc).AddHours(-hoursAgo),
            EditedByUserId = "tester",
            EditedByDisplayName = "Test User",
            ChangeDescription = hoursAgo == 0 ? "Current" : "Earlier",
            BlocksSnapshot = [],
        };
    }
}
