using FluentAssertions;
using Tempo.Blazor.Components.Overlay;
using Tempo.Blazor.Components.Tags;
using Tempo.Blazor.Interfaces;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.Tags;

file record TestTag(string Id, string Name, string Color) : ITag;

/// <summary>
/// Fáze 8a green pin (plan 48c82ec9). <c>_searchText</c> is already cleared on
/// <c>SetOpen(false)</c> and when <c>ToggleOpen</c> opens — TestMaster's
/// „Escape drží hledaný text“ pin is stale. Overlay dismiss is pinned via
/// <c>IsOpenChanged.InvokeAsync(false)</c> (not only the trigger toggle).
/// Not skipped.
/// </summary>
public class TmTagPickerCloseResetsSearchTests : LocalizationTestBase
{
    [Fact]
    public void Reopening_ClearsTheSearchQuery()
    {
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, Tags())
            .Add(c => c.SelectedTags, new List<ITag>())
            .Add(c => c.AllowCreate, true));

        cut.Find(".tm-tag-picker-trigger").Click();
        cut.Find(".tm-tag-picker-search").Input("xyz");
        cut.Find(".tm-tag-picker-search").GetAttribute("value").Should().Be("xyz");

        // Toggle closed (search stays until the next open) then reopen — ToggleOpen
        // clears _searchText when opening, so the full unselected list returns.
        cut.Find(".tm-tag-picker-trigger").Click();
        cut.Find(".tm-tag-picker-trigger").Click();

        cut.Find(".tm-tag-picker-search").GetAttribute("value").Should().BeEmpty(
            "reopening clears the search so the full unselected list returns (TAGPICKER-CLOSE-RESETS-SEARCH, already on main)");
        cut.FindAll(".tm-tag-option").Count.Should().Be(2);
    }

    [Fact]
    public void OverlayIsOpenChangedFalse_ThenReopen_ClearsTheSearchQuery()
    {
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, Tags())
            .Add(c => c.SelectedTags, new List<ITag>())
            .Add(c => c.AllowCreate, true));

        cut.Find(".tm-tag-picker-trigger").Click();
        cut.Find(".tm-tag-picker-search").Input("xyz");
        cut.Find(".tm-tag-picker-search").GetAttribute("value").Should().Be("xyz");

        var overlay = cut.FindComponent<TmOverlayPanel>();
        cut.InvokeAsync(() => overlay.Instance.IsOpenChanged.InvokeAsync(false))
            .GetAwaiter().GetResult();

        cut.FindAll(".tm-tag-picker-dropdown").Should().BeEmpty(
            "IsOpenChanged(false) is the overlay dismiss path (Escape / outside) — SetOpen(false) closes the panel");

        cut.Find(".tm-tag-picker-trigger").Click();

        cut.Find(".tm-tag-picker-search").GetAttribute("value").Should().BeEmpty(
            "reopening after overlay IsOpenChanged(false) returns an empty search (select/create also close via SetOpen(false))");
        cut.FindAll(".tm-tag-option").Count.Should().Be(2);
    }

    private static List<ITag> Tags() =>
    [
        new TestTag("t1", "Bug", "#ef4444"),
        new TestTag("t2", "Feature", "#3b82f6"),
    ];
}
