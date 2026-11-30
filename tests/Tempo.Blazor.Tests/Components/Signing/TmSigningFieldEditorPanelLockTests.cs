using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Tempo.Blazor.Abstractions.Models;
using Tempo.Blazor.Components.Signing;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.Signing;

/// <summary>
/// Plan 146c7e1b, phase 35 (decision <c>SIGNING-LOCKED-FIELDS-READONLY</c>): the accessible names of the option rows,
/// the lock note and the root naming, and the locked editors (text readonly, select aria-readonly, number readonly,
/// editing actions not rendered). The older panel contract lives in <see cref="TmSigningFieldEditorPanelTests"/>.
/// </summary>
public class TmSigningFieldEditorPanelLockTests : LocalizationTestBase
{
    // ── Phase 35 (plan 146c7e1b): accessible names, lock note, readonly text editors ─────────

    [Fact]
    public void OptionRows_ValueInputAndRowButtons_CarryAnOrdinalAriaLabel()
    {
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateChoiceField(SigningFieldType.Radio)));

        var rows = cut.FindAll(".tm-signing-field-editor-panel__option-row");
        rows.Should().HaveCount(2);
        for (var i = 0; i < rows.Count; i++)
        {
            var n = i + 1;
            var row = rows[i];
            row.QuerySelector(".tm-signing-field-editor-panel__option-value")!
                .GetAttribute("aria-label").Should().Be($"Option {n} value");
            row.QuerySelector(".tm-signing-field-editor-panel__move-option-up")!
                .GetAttribute("aria-label").Should().Be($"Move option {n} up");
            row.QuerySelector(".tm-signing-field-editor-panel__move-option-down")!
                .GetAttribute("aria-label").Should().Be($"Move option {n} down");
            row.QuerySelector(".tm-signing-field-editor-panel__remove-option")!
                .GetAttribute("aria-label").Should().Be($"Remove option {n}");
        }
    }

    [Fact]
    public void OptionRows_AriaLabelsAreLocalized()
    {
        UseCzechLocalization();
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateChoiceField(SigningFieldType.Select)));

        var row = cut.FindAll(".tm-signing-field-editor-panel__option-row")[1];
        row.QuerySelector(".tm-signing-field-editor-panel__option-value")!
            .GetAttribute("aria-label").Should().Be("Hodnota možnosti 2");
        row.QuerySelector(".tm-signing-field-editor-panel__remove-option")!
            .GetAttribute("aria-label").Should().Be("Odebrat možnost 2");
    }

    [Fact]
    public void Panel_Root_IsNamedByItsTitle()
    {
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField()));

        var aside = cut.Find("aside.tm-signing-field-editor-panel");
        var title = cut.Find(".tm-signing-field-editor-panel__title");
        title.Id.Should().NotBeNullOrWhiteSpace();
        aside.GetAttribute("aria-labelledby").Should().Be(title.Id);
        aside.HasAttribute("aria-describedby").Should().BeFalse("an editable panel has no lock note to describe");
        cut.FindAll(".tm-signing-field-editor-panel__lock-note").Should().BeEmpty();
    }

    [Fact]
    public void Panel_Locked_RendersAVisibleLockNote_DescribingTheRoot()
    {
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.ReadOnly, true));

        var aside = cut.Find("aside.tm-signing-field-editor-panel");
        var note = cut.Find(".tm-signing-field-editor-panel__lock-note");
        note.Id.Should().NotBeNullOrWhiteSpace();
        note.TextContent.Should().Contain("locked");
        note.HasAttribute("hidden").Should().BeFalse("the note is visible, not only announced");
        aside.GetAttribute("aria-describedby").Should().Be(note.Id);
        aside.GetAttribute("aria-labelledby").Should().Be(cut.Find(".tm-signing-field-editor-panel__title").Id);
    }

    [Fact]
    public void Panel_EmptyState_HasNoDanglingLabelReference()
    {
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.ReadOnly, true));

        var aside = cut.Find("aside.tm-signing-field-editor-panel");
        aside.HasAttribute("aria-labelledby").Should().BeFalse();
        aside.HasAttribute("aria-describedby").Should().BeFalse();
    }

    [Fact]
    public void Panel_TwoInstances_UseDistinctReferenceIds()
    {
        var first = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField()).Add(p => p.ReadOnly, true));
        var second = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField()).Add(p => p.ReadOnly, true));

        first.Find(".tm-signing-field-editor-panel__title").Id
            .Should().NotBe(second.Find(".tm-signing-field-editor-panel__title").Id);
        first.Find(".tm-signing-field-editor-panel__lock-note").Id
            .Should().NotBe(second.Find(".tm-signing-field-editor-panel__lock-note").Id);
    }

    [Fact]
    public void ReadOnlyCheckbox_IsDescribedByItsHelp_LockedOrNot_AndIsDisabledWhenLocked()
    {
        var editable = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField()));
        var input = editable.Find(".tm-signing-field-editor-panel__readonly");
        var help = editable.Find(".tm-signing-field-editor-panel__toggles .tm-checkbox-help");
        help.TextContent.Trim().Should().NotBeEmpty();
        input.GetAttribute("aria-describedby").Should().Be(help.Id);
        input.HasAttribute("disabled").Should().BeFalse();

        var locked = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField()).Add(p => p.ReadOnly, true));
        var lockedInput = locked.Find(".tm-signing-field-editor-panel__readonly");
        var lockedHelp = locked.Find(".tm-signing-field-editor-panel__toggles .tm-checkbox-help");
        lockedInput.GetAttribute("aria-describedby").Should().Be(lockedHelp.Id,
            "the lock note describes the root, not every control");
        lockedInput.HasAttribute("disabled").Should().BeTrue("the Read-only flag is part of the lock");
    }

    [Fact]
    public void ReadOnlyToggle_WhenLocked_RaisesNoFieldChanged()
    {
        var changes = 0;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.ReadOnly, true)
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, _ => changes++)));

        // bUnit dispatches the change on a disabled checkbox, as a stray event would.
        cut.Find(".tm-signing-field-editor-panel__readonly").Change(true);

        changes.Should().Be(0);
    }

    [Fact]
    public void Locked_TextEditors_AreReadonlyNotDisabled_InEverySection()
    {
        var field = CreateField();
        field.Validation = new SigningFieldValidation { Pattern = "^a", Min = "1", Max = "9", Message = "no" };
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, field)
                      .Add(p => p.ReadOnly, true));

        foreach (var selector in new[]
        {
            ".tm-signing-field-editor-panel__name",
            ".tm-signing-field-editor-panel__field-title-input",
            ".tm-signing-field-editor-panel__description",
            ".tm-signing-field-editor-panel__validation-pattern",
            ".tm-signing-field-editor-panel__validation-min",
            ".tm-signing-field-editor-panel__validation-max",
            ".tm-signing-field-editor-panel__validation-message",
        })
        {
            var element = cut.Find(selector);
            element.HasAttribute("readonly").Should().BeTrue($"{selector} is a text editor: readonly");
            element.HasAttribute("disabled").Should().BeFalse($"{selector} stays enabled so its value reads at full contrast");
        }

        // Number inputs lock through the core TmNumberInput.ReadOnly; a checkbox has no read-only mode.
        var fontSize = cut.Find(".tm-signing-field-editor-panel__font-size");
        fontSize.HasAttribute("readonly").Should().BeTrue();
        fontSize.HasAttribute("disabled").Should().BeFalse();
        cut.Find(".tm-signing-field-editor-panel__required").HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public void Locked_Selects_AreAriaReadonly_NotDisabled()
    {
        var field = CreateChoiceField(SigningFieldType.Select);
        field.Validation = new SigningFieldValidation { Pattern = "^a" };
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, field)
                      .Add(p => p.ReadOnly, true));

        foreach (var selector in new[]
        {
            ".tm-signing-field-editor-panel__type",
            ".tm-signing-field-editor-panel__submitter",
            ".tm-signing-field-editor-panel__default-option",
            ".tm-signing-field-editor-panel__font-family",
            ".tm-signing-field-editor-panel__align",
        })
        {
            var select = cut.Find(selector);
            select.GetAttribute("aria-readonly").Should().Be("true", selector);
            select.HasAttribute("disabled").Should().BeFalse($"{selector} stays a readable, focusable value");
        }

        var textField = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField()).Add(p => p.ReadOnly, true));
        textField.Find(".tm-signing-field-editor-panel__validation-mode").GetAttribute("aria-readonly").Should().Be("true");
    }

    [Fact]
    public void Locked_Selects_RaiseNoFieldChanged()
    {
        var changes = 0;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.ReadOnly, true)
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, _ => changes++)));

        cut.Find(".tm-signing-field-editor-panel__type").Change(SigningFieldType.Number.ToString());
        cut.Find(".tm-signing-field-editor-panel__submitter").Change("role-b");

        changes.Should().Be(0);
    }

    [Fact]
    public void Locked_GeometryInputs_AreReadonly_AndRaiseNoFieldChanged()
    {
        var changes = 0;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, WithArea(CreateField(SigningFieldType.Signature)))
                      .Add(p => p.ShowGeometry, true)
                      .Add(p => p.PageWidth, 1000)
                      .Add(p => p.PageHeight, 1000)
                      .Add(p => p.ReadOnly, true)
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, _ => changes++)));

        foreach (var name in new[] { "x", "y", "width", "height" })
        {
            var input = cut.Find($".tm-signing-field-editor-panel__geometry-{name}");
            input.HasAttribute("readonly").Should().BeTrue(name);
            input.HasAttribute("disabled").Should().BeFalse(name);
            input.Change("123");
        }

        changes.Should().Be(0);
    }

    [Fact]
    public void Locked_EditingOnlyActions_AreNotRendered()
    {
        var radio = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateChoiceField(SigningFieldType.Radio))
                      .Add(p => p.ReadOnly, true));
        foreach (var cls in new[] { "add-option", "move-option-up", "move-option-down", "remove-option", "map-option", "copy-to-pages", "open-conditions" })
        {
            radio.FindAll($".tm-signing-field-editor-panel__{cls}").Should().BeEmpty($"{cls} is an editing action");
        }

        var number = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField(SigningFieldType.Number))
                      .Add(p => p.ReadOnly, true));
        number.FindAll(".tm-signing-field-editor-panel__open-formula").Should().BeEmpty();

        // and they are back when the panel is editable
        var editable = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateChoiceField(SigningFieldType.Radio)));
        foreach (var cls in new[] { "add-option", "move-option-up", "move-option-down", "remove-option", "map-option", "copy-to-pages", "open-conditions" })
        {
            editable.FindAll($".tm-signing-field-editor-panel__{cls}").Should().NotBeEmpty(cls);
        }
    }

    [Fact]
    public void Locked_SectionToggles_StayEnabled_AndCollapseAndExpand()
    {
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.ReadOnly, true));

        var toggle = cut.Find("[data-section='validation']");
        toggle.HasAttribute("disabled").Should().BeFalse("expanding a section is view state, not an edit");
        toggle.GetAttribute("aria-expanded").Should().Be("true");
        cut.FindAll("#tm-signing-field-editor-section-validation").Should().HaveCount(1);

        toggle.Click();
        cut.Find("[data-section='validation']").GetAttribute("aria-expanded").Should().Be("false");
        cut.FindAll("#tm-signing-field-editor-section-validation").Should().BeEmpty();

        cut.Find("[data-section='validation']").Click();
        cut.Find("[data-section='validation']").GetAttribute("aria-expanded").Should().Be("true");
        cut.FindAll("#tm-signing-field-editor-section-validation").Should().HaveCount(1);
    }

    [Fact]
    public void Locked_LocalizationCultureSelect_StaysEnabled()
    {
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.ShowLocalizationEditor, true)
                      .Add(p => p.SupportedCultures, new[] { "cs-CZ", "en-US" })
                      .Add(p => p.ReadOnly, true));

        var culture = cut.Find(".tm-signing-field-editor-panel__localization-culture");
        culture.HasAttribute("disabled").Should().BeFalse("switching the culture only changes which translation is shown");
        culture.HasAttribute("aria-readonly").Should().BeFalse();
        cut.Find("[data-section='localization']").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public void Locked_Conditions_AreShownReadOnly_WithoutTheEditingButton()
    {
        var field = CreateField();
        field.Conditions =
        [
            new SigningFieldCondition { FieldUuid = "field-2", Action = SigningConditionAction.NotEmpty }
        ];
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, field)
                      .Add(p => p.Fields, CreateFields())
                      .Add(p => p.ReadOnly, true));

        cut.FindAll(".tm-signing-field-editor-panel__open-conditions").Should().BeEmpty();
        cut.FindAll(".tm-signing-field-editor-panel__condition-builder").Should().HaveCount(1,
            "a locked panel still shows the rules the field carries");
    }

    [Fact]
    public void Locked_NoRules_RendersNoRulesSection()
    {
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.ReadOnly, true));

        cut.FindAll("[data-section='rules']").Should().BeEmpty("with no action to offer and nothing to show the section is omitted");
    }

    [Fact]
    public void TextAreas_KeepTheCoreClasses_NextToTheHookClass()
    {
        var unlocked = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField()));
        var description = unlocked.Find(".tm-signing-field-editor-panel__description");
        description.ClassList.Should().Contain(["tm-input", "tm-textarea"],
            "the hook class must not replace the core textarea classes");
        description.ClassList.Should().NotContain("tm-input-readonly");

        var locked = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField()).Add(p => p.ReadOnly, true));
        locked.Find(".tm-signing-field-editor-panel__description").ClassList
            .Should().Contain(["tm-input", "tm-textarea", "tm-input-readonly"]);
    }

    [Fact]
    public void Root_DoesNotRenderAriaLabelledBy_WhenTheHostNamesIt()
    {
        var byLabel = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .AddUnmatched("aria-label", "Inspector"));
        var aside = byLabel.Find("aside.tm-signing-field-editor-panel");
        aside.GetAttribute("aria-label").Should().Be("Inspector");
        aside.HasAttribute("aria-labelledby").Should().BeFalse("aria-labelledby would win over the host's aria-label");

        var byLabelledBy = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .AddUnmatched("aria-labelledby", "host-heading"));
        byLabelledBy.Find("aside.tm-signing-field-editor-panel").GetAttribute("aria-labelledby").Should().Be("host-heading");
    }

    [Fact]
    public void OptionRow_ButtonsPrecedeTheMapButton_SoNarrowRowsKeepOneButtonStrip()
    {
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateChoiceField(SigningFieldType.Radio)));

        var html = cut.Find(".tm-signing-field-editor-panel__option-row").InnerHtml;
        var positions = new[] { "__option-value", "__move-option-up", "__move-option-down", "__remove-option", "__map-option" }
            .Select(name => html.IndexOf("tm-signing-field-editor-panel" + name, StringComparison.Ordinal))
            .ToList();
        positions.Should().OnlyContain(position => position >= 0);
        positions.Should().BeInAscendingOrder();
    }

    [Fact]
    public void Locked_OptionValues_AreReadonly()
    {
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateChoiceField(SigningFieldType.Select))
                      .Add(p => p.ReadOnly, true));

        cut.FindAll(".tm-signing-field-editor-panel__option-value").Should().HaveCount(2)
            .And.OnlyContain(input => input.HasAttribute("readonly") && !input.HasAttribute("disabled"));
        cut.FindAll(".tm-signing-field-editor-panel__option-row button").Should().BeEmpty(
            "move / remove are editing actions: a locked panel does not render them");
    }

    [Fact]
    public void Locked_TextEditors_AreInTheTabOrder()
    {
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.ReadOnly, true));

        foreach (var selector in new[] { ".tm-signing-field-editor-panel__name", ".tm-signing-field-editor-panel__description" })
        {
            var element = cut.Find(selector);
            element.HasAttribute("disabled").Should().BeFalse();
            element.GetAttribute("tabindex").Should().NotBe("-1", "a locked value must stay reachable with Tab");
        }
    }

    [Fact]
    public void Locked_InputEvent_ReachingAReadonlyEditor_IsStillRejected_ByTheComponent()
    {
        // A browser never fires input/change on a readonly control (paste and drop included), but the
        // component must not rely on that alone: the update path refuses every edit while locked.
        var changes = 0;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateChoiceField(SigningFieldType.Select))
                      .Add(p => p.ReadOnly, true)
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, _ => changes++)));

        cut.Find(".tm-signing-field-editor-panel__name").Input("pasted");
        cut.Find(".tm-signing-field-editor-panel__name").Change("dropped");
        cut.Find(".tm-signing-field-editor-panel__description").Input("pasted");
        cut.Find("[data-option-uuid='option-a'] .tm-signing-field-editor-panel__option-value").Change("dropped");

        changes.Should().Be(0);
        cut.Find(".tm-signing-field-editor-panel__name").GetAttribute("value").Should().Be("Full name");
    }

    [Fact]
    public void Unlocked_TextEditors_AreEditable()
    {
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField()));

        cut.Find(".tm-signing-field-editor-panel__name").HasAttribute("readonly").Should().BeFalse();
        cut.Find(".tm-signing-field-editor-panel__description").HasAttribute("readonly").Should().BeFalse();
    }

    private static SigningField WithArea(SigningField field)
    {
        field.Areas = [new SigningFieldArea { Uuid = "area-1", Page = 0, X = 0.1, Y = 0.2, Width = 0.3, Height = 0.4 }];
        return field;
    }

    private static SigningField CreateField(SigningFieldType type = SigningFieldType.Text)
    {
        return new SigningField
        {
            Uuid = "field-1",
            Name = "Full name",
            Title = "Full legal name",
            Description = "Use your legal name.",
            Type = type,
            SubmitterUuid = "role-a",
            Preferences = new SigningFieldPreferences
            {
                Color = "#2563eb",
                Align = "left",
                FontFamily = "sans",
                FontSize = 14
            }
        };
    }

    private static SigningField CreateChoiceField(SigningFieldType type)
    {
        var field = CreateField(type);
        field.Options =
        [
            new SigningFieldOption { Uuid = "option-a", Value = "One" },
            new SigningFieldOption { Uuid = "option-b", Value = "Two" }
        ];

        return field;
    }

    private static IReadOnlyList<SigningField> CreateFields()
    {
        return
        [
            CreateField(),
            new SigningField { Uuid = "country", Name = "Country", Type = SigningFieldType.Select }
        ];
    }
}
