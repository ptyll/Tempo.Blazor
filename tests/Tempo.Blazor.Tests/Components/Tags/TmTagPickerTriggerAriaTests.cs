using FluentAssertions;
using Tempo.Blazor.Components.Tags;
using Tempo.Blazor.Interfaces;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.Tags;

file record TestTag(string Id, string Name, string Color) : ITag;

/// <summary>
/// Fáze 8a red repro (plan 48c82ec9). Un-skip in Fáze 8c
/// (<c>f5c242b6-e8d2-4de9-a78a-b85c18f43f15</c>) after
/// <c>TM-2.19-UPSTREAM-API</c>. The <c>+</c> trigger has only
/// <c>aria-label</c>; Fáze 5 moved combobox ARIA onto the search input.
/// <c>aria-controls</c> is present only while the panel is open (the
/// listbox is not in the tree when closed). Without AllowCreate the
/// panel itself is the listbox, so 8c sets <c>TmOverlayPanel.Id=@ListboxId</c>
/// and the open trigger names that existing node. With AllowCreate the
/// inner <c>.tm-tag-picker-listbox</c> already carries the id. <c>aria-haspopup="dialog"</c>
/// with AllowCreate is flagged for Pavel (APG wants listbox) — 8c does
/// not silently change it.
/// </summary>
public class TmTagPickerTriggerAriaTests : LocalizationTestBase
{
    private const string SkipReason =
        "Fáze 8c (f5c242b6): TmTagPicker trigger ARIA — docs/testmaster-upstream-2.19-inventory.md";

    [Fact(Skip = SkipReason)]
    public void Trigger_WhenClosed_HasExpandedAndHasPopup_ButNoControls()
    {
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, Tags())
            .Add(c => c.SelectedTags, new List<ITag>()));

        var trigger = cut.Find(".tm-tag-picker-trigger");
        trigger.GetAttribute("aria-expanded").Should().Be("false");
        trigger.GetAttribute("aria-haspopup").Should().Be("listbox",
            "without AllowCreate the panel is Role=listbox (Fáze 5 DOM)");
        trigger.HasAttribute("aria-controls").Should().BeFalse(
            "aria-controls names a listbox that is not in the tree while closed (TAGPICKER-TRIGGER-ARIA)");
    }

    [Fact(Skip = SkipReason)]
    public void Trigger_WhenOpen_PointsAriaControlsAtTheListbox()
    {
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, Tags())
            .Add(c => c.SelectedTags, new List<ITag>()));

        cut.Find(".tm-tag-picker-trigger").Click();

        var trigger = cut.Find(".tm-tag-picker-trigger");
        trigger.GetAttribute("aria-expanded").Should().Be("true");
        var controls = trigger.GetAttribute("aria-controls");
        controls.Should().NotBeNullOrWhiteSpace(
            "an open trigger points aria-controls at the listbox id");
        var listbox = cut.Find($"#{controls}");
        listbox.Should().NotBeNull(
            "without AllowCreate TmOverlayPanel.Id=@ListboxId so aria-controls names an existing node");
        listbox.GetAttribute("role").Should().Be("listbox");
        listbox.ClassList.Should().Contain("tm-overlay-panel",
            "the panel itself is the listbox when there is no inner AllowCreate listbox");
    }

    [Fact(Skip = SkipReason)]
    public void Trigger_AllowCreate_HasPopupDialog_AndExpands()
    {
        var cut = Render<TmTagPicker>(p => p
            .Add(c => c.AllTags, Tags())
            .Add(c => c.SelectedTags, new List<ITag>())
            .Add(c => c.AllowCreate, true));

        var trigger = cut.Find(".tm-tag-picker-trigger");
        trigger.GetAttribute("aria-haspopup").Should().Be("dialog",
            "AllowCreate panel is Role=dialog (Fáze 5). Flagged for Pavel: APG combobox wants listbox — 8c does not silently change this.");
        trigger.GetAttribute("aria-expanded").Should().Be("false");
        trigger.HasAttribute("aria-controls").Should().BeFalse();

        trigger.Click();

        var open = cut.Find(".tm-tag-picker-trigger");
        open.GetAttribute("aria-expanded").Should().Be("true");
        var controls = open.GetAttribute("aria-controls");
        controls.Should().NotBeNullOrWhiteSpace(
            "AllowCreate open trigger still names the inner listbox");
        var listbox = cut.Find($"#{controls}");
        listbox.ClassList.Should().Contain("tm-tag-picker-listbox",
            "AllowCreate keeps ListboxId on the inner listbox — OverlayPanel must not also take that id");
    }

    private static List<ITag> Tags() =>
    [
        new TestTag("t1", "Bug", "#ef4444"),
        new TestTag("t2", "Feature", "#3b82f6"),
    ];
}
