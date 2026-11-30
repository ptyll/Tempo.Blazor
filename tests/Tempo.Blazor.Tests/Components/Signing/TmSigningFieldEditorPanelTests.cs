using System.Text.RegularExpressions;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Tempo.Blazor.Abstractions.Models;
using Tempo.Blazor.Components.Signing;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.Signing;

public class TmSigningFieldEditorPanelTests : LocalizationTestBase
{
    [Fact]
    public void Render_NoSelectedField_ShowsEmptyState()
    {
        var cut = Render<TmSigningFieldEditorPanel>();

        cut.Find(".tm-signing-field-editor-panel__empty").TextContent.Should().Contain("Select a field");
    }

    [Fact]
    public void Render_WithField_ShowsPanelTitle()
    {
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField()));

        cut.Find(".tm-signing-field-editor-panel__title").TextContent.Should().Contain("Full name");
    }

    [Fact]
    public void ChangeType_InvokesFieldChanged()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, field => captured = field)));

        cut.Find(".tm-signing-field-editor-panel__type").Change(SigningFieldType.Number.ToString());

        captured.Should().NotBeNull();
        captured!.Type.Should().Be(SigningFieldType.Number);
    }

    [Fact]
    public void ChangeType_FromChoiceToSignature_RemovesChoiceOptionsAndInvalidDefault()
    {
        SigningField? captured = null;
        var field = CreateChoiceField(SigningFieldType.Select);
        field.DefaultValue = "option-a";
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, field)
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, changed => captured = changed)));

        cut.Find(".tm-signing-field-editor-panel__type").Change(SigningFieldType.Signature.ToString());

        captured.Should().NotBeNull();
        captured!.Type.Should().Be(SigningFieldType.Signature);
        captured.Options.Should().BeEmpty();
        captured.DefaultValue.Should().BeNull();
    }

    [Fact]
    public void ChangeType_ToChoice_AddsDefaultOptionsWhenMissing()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, changed => captured = changed)));

        cut.Find(".tm-signing-field-editor-panel__type").Change(SigningFieldType.Select.ToString());

        captured.Should().NotBeNull();
        captured!.Type.Should().Be(SigningFieldType.Select);
        captured.Options.Select(option => option.Value).Should().Equal("Option 1", "Option 2");
    }

    /// <summary>
    /// Fáze 4g (plan b75365fb): the panel root is an <c>&lt;aside&gt;</c> (implicit role
    /// complementary) and ARIA 1.2 does NOT support <c>aria-readonly</c> on complementary —
    /// the attribute used to sit on the root and told a screen reader nothing. The lock is
    /// announced where it applies: the text editors render <c>readonly</c>, the selects
    /// <c>aria-readonly</c> (phase 35, <c>SIGNING-LOCKED-FIELDS-READONLY</c>) and only the controls
    /// that have no read-only mode (checkboxes, radios, the colour input) render <c>disabled</c>. Hosts that need
    /// the locked panel key off the stable <c>tm-signing-field-editor-panel--readonly</c> root
    /// class (kept byte-identical).
    /// </summary>
    [Fact]
    public void ReadOnly_RootAside_HasNoAriaReadonly_KeepsTheReadonlyClass()
    {
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.ReadOnly, true));

        var aside = cut.Find("aside.tm-signing-field-editor-panel");
        aside.HasAttribute("aria-readonly").Should().BeFalse(
            "aria-readonly is not a supported attribute on role=complementary (ARIA 1.2)");
        aside.ClassList.Should().Contain("tm-signing-field-editor-panel--readonly",
            "the stable root class is the host hook for the locked panel");

        // The lock is announced on the controls themselves — a text editor is readonly, a select is aria-readonly.
        cut.Find(".tm-signing-field-editor-panel__name").HasAttribute("readonly").Should().BeTrue();
        cut.Find(".tm-signing-field-editor-panel__type").GetAttribute("aria-readonly").Should().Be("true");
    }

    [Fact]
    public void Editable_RootAside_HasNoAriaReadonly_Either()
    {
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField()));

        var aside = cut.Find("aside.tm-signing-field-editor-panel");
        aside.HasAttribute("aria-readonly").Should().BeFalse(
            "aria-readonly=\"false\" on complementary was as invalid as \"true\"");
        aside.ClassList.Should().NotContain("tm-signing-field-editor-panel--readonly");
    }

    [Fact]
    public void ReadOnly_LocksControls_TextReadonly_SelectAriaReadonly()
    {
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.ReadOnly, true));

        var name = cut.Find(".tm-signing-field-editor-panel__name");
        name.HasAttribute("readonly").Should().BeTrue();
        name.HasAttribute("disabled").Should().BeFalse("a readonly text value stays readable at full contrast and in the Tab order");
        var type = cut.Find(".tm-signing-field-editor-panel__type");
        type.GetAttribute("aria-readonly").Should().Be("true");
        type.HasAttribute("disabled").Should().BeFalse("a readonly select stays focusable and readable");
    }

    [Fact]
    public void EditName_InvokesFieldChanged()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, field => captured = field)));

        cut.Find(".tm-signing-field-editor-panel__name").Change("Legal name");

        captured.Should().NotBeNull();
        captured!.Name.Should().Be("Legal name");
    }

    [Fact]
    public void EditTitle_InvokesFieldChanged()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, field => captured = field)));

        cut.Find(".tm-signing-field-editor-panel__field-title-input").Change("Your full legal name");

        captured.Should().NotBeNull();
        captured!.Title.Should().Be("Your full legal name");
    }

    [Fact]
    public void EditDescription_InvokesFieldChanged()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, field => captured = field)));

        cut.Find(".tm-signing-field-editor-panel__description").Change("Use the name from your ID.");

        captured.Should().NotBeNull();
        captured!.Description.Should().Be("Use the name from your ID.");
    }

    [Fact]
    public void ToggleRequired_InvokesFieldChanged()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, field => captured = field)));

        cut.Find(".tm-signing-field-editor-panel__required").Change(true);

        captured.Should().NotBeNull();
        captured!.Required.Should().BeTrue();
    }

    [Fact]
    public void ToggleReadOnly_InvokesFieldChanged()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, field => captured = field)));

        cut.Find(".tm-signing-field-editor-panel__readonly").Change(true);

        captured.Should().NotBeNull();
        captured!.ReadOnly.Should().BeTrue();
    }

    [Fact]
    public void TogglePrefillable_InvokesFieldChanged()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, field => captured = field)));

        cut.Find(".tm-signing-field-editor-panel__prefillable").Change(true);

        captured.Should().NotBeNull();
        captured!.Prefillable.Should().BeTrue();
    }

    [Fact]
    public void SelectSubmitterRole_InvokesFieldChanged()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.SubmitterRoles, CreateRoles())
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, field => captured = field)));

        cut.Find(".tm-signing-field-editor-panel__submitter").Change("role-b");

        captured.Should().NotBeNull();
        captured!.SubmitterUuid.Should().Be("role-b");
    }

    [Theory]
    [InlineData(SigningFieldType.Select)]
    [InlineData(SigningFieldType.Radio)]
    [InlineData(SigningFieldType.Multiple)]
    public void ChoiceField_RendersOptionsEditor(SigningFieldType type)
    {
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateChoiceField(type)));

        cut.Find(".tm-signing-field-editor-panel__options").TextContent.Should().Contain("Options");
    }

    [Fact]
    public void AddOption_InvokesFieldChanged()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateChoiceField(SigningFieldType.Select))
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, field => captured = field)));

        cut.Find(".tm-signing-field-editor-panel__add-option").Click();

        captured.Should().NotBeNull();
        captured!.Options.Should().HaveCount(3);
        captured.Options.Last().Value.Should().Be("Option 3");
    }

    [Fact]
    public void RenameOption_InvokesFieldChanged()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateChoiceField(SigningFieldType.Select))
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, field => captured = field)));

        cut.Find("[data-option-uuid='option-a'] .tm-signing-field-editor-panel__option-value").Change("Czech Republic");

        captured.Should().NotBeNull();
        captured!.Options.First(option => option.Uuid == "option-a").Value.Should().Be("Czech Republic");
    }

    [Fact]
    public void RemoveOption_InvokesFieldChanged()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateChoiceField(SigningFieldType.Select))
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, field => captured = field)));

        cut.Find("[data-option-uuid='option-b'] .tm-signing-field-editor-panel__remove-option").Click();

        captured.Should().NotBeNull();
        captured!.Options.Select(option => option.Uuid).Should().NotContain("option-b");
    }

    [Fact]
    public void MoveOptionDown_ReordersOptions()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateChoiceField(SigningFieldType.Select))
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, field => captured = field)));

        cut.Find("[data-option-uuid='option-a'] .tm-signing-field-editor-panel__move-option-down").Click();

        captured.Should().NotBeNull();
        captured!.Options[0].Uuid.Should().Be("option-b");
        captured.Options[1].Uuid.Should().Be("option-a");
    }

    [Fact]
    public void DefaultValueSelect_UpdatesDefaultValue()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateChoiceField(SigningFieldType.Select))
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, field => captured = field)));

        cut.Find(".tm-signing-field-editor-panel__default-option").Change("option-b");

        captured.Should().NotBeNull();
        captured!.DefaultValue.Should().Be("option-b");
    }

    [Fact]
    public void OptionMapButton_InvokesMappingCallback()
    {
        TmSigningFieldOptionAreaMappingEventArgs? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateChoiceField(SigningFieldType.Radio))
                      .Add(p => p.OptionAreaMappingRequested, EventCallback.Factory.Create<TmSigningFieldOptionAreaMappingEventArgs>(this, args => captured = args)));

        cut.Find("[data-option-uuid='option-a'] .tm-signing-field-editor-panel__map-option").Click();

        captured.Should().NotBeNull();
        captured!.Field.Uuid.Should().Be("field-1");
        captured.Option.Uuid.Should().Be("option-a");
    }

    [Fact]
    public void ValidationNone_ClearsValidation()
    {
        SigningField? captured = null;
        var field = CreateField();
        field.Validation = new SigningFieldValidation { Pattern = "\\d+" };
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, field)
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, changed => captured = changed)));

        cut.Find(".tm-signing-field-editor-panel__validation-mode").Change("None");

        captured.Should().NotBeNull();
        captured!.Validation.Should().BeNull();
    }

    [Fact]
    public void ValidationRegex_UpdatesPattern()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, field => captured = field)));

        cut.Find(".tm-signing-field-editor-panel__validation-mode").Change("Regex");
        cut.Find(".tm-signing-field-editor-panel__validation-pattern").Change("^[A-Z]+$");

        captured.Should().NotBeNull();
        captured!.Validation!.Pattern.Should().Be("^[A-Z]+$");
    }

    [Fact]
    public void TextLengthValidation_UpdatesMinMaxAndMessage()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, field => captured = field)));

        cut.Find(".tm-signing-field-editor-panel__validation-min").Change("2");
        cut.Find(".tm-signing-field-editor-panel__validation-max").Change("80");
        cut.Find(".tm-signing-field-editor-panel__validation-message").Change("Use 2 to 80 characters.");

        captured.Should().NotBeNull();
        captured!.Validation!.Min.Should().Be("2");
        captured.Validation.Max.Should().Be("80");
        captured.Validation.Message.Should().Be("Use 2 to 80 characters.");
    }

    [Fact]
    public void LocalizationEditor_UpdatesLocalizedFieldText()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.SupportedCultures, new[] { "en-US", "cs-CZ" })
                      .Add(p => p.ShowLocalizationEditor, true)
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, field => captured = field)));

        cut.Find(".tm-signing-field-editor-panel__localization-culture").Change("cs-CZ");
        cut.Find(".tm-signing-field-editor-panel__localized-label").Change("Celé jméno");
        cut.Find(".tm-signing-field-editor-panel__localized-title").Change("Vaše celé jméno");
        cut.Find(".tm-signing-field-editor-panel__localized-description").Change("Použijte jméno z dokladu.");
        cut.Find(".tm-signing-field-editor-panel__localized-placeholder").Change("Jan Novák");
        cut.Find(".tm-signing-field-editor-panel__localized-validation-message").Change("Jméno je povinné.");

        captured.Should().NotBeNull();
        captured!.Labels.Translations["cs-CZ"].Should().Be("Celé jméno");
        captured.Titles.Translations["cs-CZ"].Should().Be("Vaše celé jméno");
        captured.Descriptions.Translations["cs-CZ"].Should().Be("Použijte jméno z dokladu.");
        captured.Placeholders.Translations["cs-CZ"].Should().Be("Jan Novák");
        captured.Validation!.Messages.Translations["cs-CZ"].Should().Be("Jméno je povinné.");
    }

    [Fact]
    public void LocalizationEditor_UpdatesOptionLabelWithoutChangingValue()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateChoiceField(SigningFieldType.Select))
                      .Add(p => p.SupportedCultures, new[] { "en-US", "cs-CZ" })
                      .Add(p => p.ShowLocalizationEditor, true)
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, field => captured = field)));

        cut.Find(".tm-signing-field-editor-panel__localization-culture").Change("cs-CZ");
        cut.Find("[data-localized-option-uuid='option-a'] .tm-signing-field-editor-panel__localized-option-label").Change("Jedna");

        captured.Should().NotBeNull();
        var option = captured!.Options.Single(item => item.Uuid == "option-a");
        option.Value.Should().Be("One");
        option.Labels.Translations["cs-CZ"].Should().Be("Jedna");
    }

    [Fact]
    public void LocalizationEditor_IsHiddenByDefault()
    {
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.SupportedCultures, new[] { "en-US", "cs-CZ" }));

        cut.FindAll(".tm-signing-field-editor-panel__localization").Should().BeEmpty();
    }

    [Fact]
    public void LocalizationEditor_ShowsTemplateLanguage()
    {
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.SupportedCultures, new[] { "en-US", "cs-CZ" })
                      .Add(p => p.FallbackCulture, "cs-CZ")
                      .Add(p => p.ShowLocalizationEditor, true));

        cut.Find(".tm-signing-field-editor-panel__template-language")
            .TextContent
            .Should()
            .Contain("Template language")
            .And.Contain("cs-CZ");
    }

    [Fact]
    public void LocalizationEditor_ShowsMissingTranslationWarningForActiveCulture()
    {
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.SupportedCultures, new[] { "en-US", "cs-CZ" })
                      .Add(p => p.ShowLocalizationEditor, true));

        var warning = cut.Find(".tm-signing-field-editor-panel__missing-localization");
        warning.GetAttribute("role").Should().Be("status");
        warning.GetAttribute("aria-live").Should().Be("polite");
        warning.TextContent.Should().Contain("signer-facing text");
        warning.TextContent.Should().Contain("en-US");
    }

    [Fact]
    public void LocalizationEditor_DoesNotWarnWhenActiveCultureHasTranslations()
    {
        var field = CreateField();
        field.Labels.Translations["en-US"] = "Full name";
        field.Titles.Translations["en-US"] = "Full legal name";
        field.Descriptions.Translations["en-US"] = "Use your legal name.";

        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, field)
                      .Add(p => p.SupportedCultures, new[] { "en-US", "cs-CZ" })
                      .Add(p => p.ShowLocalizationEditor, true));

        cut.FindAll(".tm-signing-field-editor-panel__missing-localization").Should().BeEmpty();
    }

    [Fact]
    public void NumberValidation_UpdatesMinMaxStep()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField(type: SigningFieldType.Number))
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, field => captured = field)));

        cut.Find(".tm-signing-field-editor-panel__validation-min").Change("10");
        cut.Find(".tm-signing-field-editor-panel__validation-max").Change("100");
        cut.Find(".tm-signing-field-editor-panel__validation-step").Change("0.5");

        captured.Should().NotBeNull();
        captured!.Validation!.Min.Should().Be("10");
        captured.Validation.Max.Should().Be("100");
        captured.Validation.Step.Should().Be("0.5");
    }

    [Fact]
    public void DateValidation_UpdatesMinMaxAndFormat()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField(type: SigningFieldType.Date))
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, field => captured = field)));

        cut.Find(".tm-signing-field-editor-panel__validation-min").Change("2026-01-01");
        cut.Find(".tm-signing-field-editor-panel__validation-max").Change("2026-12-31");
        cut.Find(".tm-signing-field-editor-panel__date-format").Change("yyyy-MM-dd");

        captured.Should().NotBeNull();
        captured!.Validation!.Min.Should().Be("2026-01-01");
        captured.Validation.Max.Should().Be("2026-12-31");
        captured.Preferences.Format.Should().Be("yyyy-MM-dd");
    }

    [Fact]
    public void SignaturePreferences_UpdateFormatAndSignatureId()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField(type: SigningFieldType.Signature))
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, field => captured = field)));

        cut.FindAll(".tm-signing-field-editor-panel__signature-format input[type='radio']")[1].Change(true);
        cut.Find(".tm-signing-field-editor-panel__signature-id").Change(true);

        captured.Should().NotBeNull();
        captured!.Preferences.Format.Should().Be("typed");
        captured.Preferences.WithSignatureId.Should().BeTrue();
    }

    [Fact]
    public void StampPreferences_UpdateWithLogo()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField(type: SigningFieldType.Stamp))
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, field => captured = field)));

        cut.Find(".tm-signing-field-editor-panel__stamp-logo").Change(true);

        captured.Should().NotBeNull();
        captured!.Preferences.WithLogo.Should().BeTrue();
    }

    [Fact]
    public void TextPreferences_UpdateFontAlignAndColor()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, field => captured = field)));

        cut.Find(".tm-signing-field-editor-panel__font-family").Change("serif");
        cut.Find(".tm-signing-field-editor-panel__font-size").Change("18");
        cut.Find(".tm-signing-field-editor-panel__align").Change("center");
        cut.Find(".tm-signing-field-editor-panel__color").Change("#123456");

        captured.Should().NotBeNull();
        captured!.Preferences.FontFamily.Should().Be("serif");
        captured.Preferences.FontSize.Should().Be(18);
        captured.Preferences.Align.Should().Be("center");
        captured.Preferences.Color.Should().Be("#123456");
    }

    [Fact]
    public void CopyToAllPagesButton_InvokesCallback()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.CopyToAllPagesRequested, EventCallback.Factory.Create<SigningField>(this, field => captured = field)));

        cut.Find(".tm-signing-field-editor-panel__copy-to-pages").Click();

        captured.Should().NotBeNull();
        captured!.Uuid.Should().Be("field-1");
    }

    [Fact]
    public void ColorInput_FallsBackToRoleHexColor()
    {
        var field = CreateField();
        field.Preferences.Color = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, field)
                      .Add(p => p.SubmitterRoles, CreateRoles()));

        cut.Find(".tm-signing-field-editor-panel__color")
            .GetAttribute("value").Should().Be("#2563eb",
                "the colour input needs a concrete colour — role-a has none, so the palette colour of its order wins");
    }

    [Fact]
    public void ColorInput_RoleWithoutColorAtLaterOrder_FallsBackToThatOrdersPaletteColor()
    {
        var field = CreateField();
        field.Preferences.Color = null;
        field.SubmitterUuid = "role-b";
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, field)
                      .Add(p => p.SubmitterRoles, CreateRoles()));

        cut.Find(".tm-signing-field-editor-panel__color")
            .GetAttribute("value").Should().Be("#16a34a");
    }

    [Fact]
    public void ColorInput_FieldWithoutSubmitterRole_FallsBackToFirstPaletteColor()
    {
        var field = CreateField();
        field.Preferences.Color = null;
        field.SubmitterUuid = "role-unknown";
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, field)
                      .Add(p => p.SubmitterRoles, CreateRoles()));

        cut.Find(".tm-signing-field-editor-panel__color")
            .GetAttribute("value").Should().Be("#2563eb");
    }

    [Fact]
    public void ColorInput_SavedPreference_BeatsTheRoleColour()
    {
        var field = CreateField();
        field.Preferences.Color = "#123456";
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, field)
                      .Add(p => p.SubmitterRoles, CreateRoles()));

        cut.Find(".tm-signing-field-editor-panel__color")
            .GetAttribute("value").Should().Be("#123456");
    }

    [Fact]
    public void ConditionButton_OpensConditionBuilder()
    {
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.Fields, CreateFields()));

        cut.Find(".tm-signing-field-editor-panel__open-conditions").Click();

        cut.Find(".tm-signing-field-editor-panel__condition-builder .tm-condition-builder")
            .Should()
            .NotBeNull();
    }

    [Fact]
    public void FormulaButton_RendersOnlyForNumberOrPayment()
    {
        var textCut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField()));
        var numberCut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField(type: SigningFieldType.Number)));

        textCut.FindAll(".tm-signing-field-editor-panel__open-formula").Should().BeEmpty();
        numberCut.FindAll(".tm-signing-field-editor-panel__open-formula").Should().HaveCount(1);
    }

    [Fact]
    public void ConditionBuilderChange_WritesConditionsToField()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.Fields, CreateFields())
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, field => captured = field)));

        cut.Find(".tm-signing-field-editor-panel__open-conditions").Click();
        cut.Find(".tm-condition-builder__field select").Change("country");
        cut.Find(".tm-condition-builder__value-select select").Change("country-cz");

        captured.Should().NotBeNull();
        captured!.Conditions.Should().ContainSingle();
        captured.Conditions[0].FieldUuid.Should().Be("country");
        captured.Conditions[0].Value.Should().Be("country-cz");
    }

    [Fact]
    public void ConditionBuilderChange_KeepsConditionBuilderOpenWhenParentPassesUpdatedField()
    {
        SigningField? current = CreateField();
        IRenderedComponent<TmSigningFieldEditorPanel>? cut = null;
        cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, current)
                      .Add(p => p.Fields, CreateFields())
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, field =>
                      {
                          current = field;
                          cut!.Render(parameters => parameters.Add(p => p.Field, current));
                      })));

        cut.Find(".tm-signing-field-editor-panel__open-conditions").Click();
        cut.Find(".tm-condition-builder__field select").Change("country");

        cut.FindAll(".tm-signing-field-editor-panel__condition-builder .tm-condition-builder")
            .Should()
            .HaveCount(1);
    }

    [Fact]
    public void FormulaSave_WritesFormulaToPreferences()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField(type: SigningFieldType.Number))
                      .Add(p => p.Fields, CreateFormulaFields())
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, field => captured = field)));

        cut.Find(".tm-signing-field-editor-panel__open-formula").Click();
        cut.Find("[data-field-uuid='subtotal']").Click();
        cut.Find(".tm-formula-builder__save").Click();

        captured.Should().NotBeNull();
        captured!.Preferences.Formula.Should().Be("{{subtotal}}");
        captured.ReadOnly.Should().BeTrue();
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

    private static SigningField WithArea(SigningField field)
    {
        field.Areas = [new SigningFieldArea { Uuid = "area-1", Page = 0, X = 0.1, Y = 0.2, Width = 0.3, Height = 0.4 }];
        return field;
    }

    private static IReadOnlyList<SigningSubmitterRole> CreateRoles()
    {
        return
        [
            new SigningSubmitterRole { Uuid = "role-a", Name = "Signer" },
            new SigningSubmitterRole { Uuid = "role-b", Name = "Approver" }
        ];
    }

    private static IReadOnlyList<SigningField> CreateFields()
    {
        return
        [
            CreateField(),
            new SigningField
            {
                Uuid = "country",
                Name = "Country",
                Type = SigningFieldType.Select,
                Options =
                [
                    new SigningFieldOption { Uuid = "country-cz", Value = "Czech Republic" },
                    new SigningFieldOption { Uuid = "country-us", Value = "United States" }
                ]
            }
        ];
    }

    [Fact]
    public void FieldEditor_TypePill_PrimarySubtle()
    {
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField()));

        var pill = cut.Find(".tm-signing-field-editor-panel__type-badge");
        pill.ClassList.Should().Contain("tm-badge-primary");
        pill.ClassList.Should().Contain("tm-badge-subtle");
        pill.ClassList.Should().Contain("tm-badge-pill");
    }

    [Fact]
    public void FieldEditor_Sections_CollapsibleWithAriaExpanded()
    {
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.ShowLocalizationEditor, true)
                      .Add(p => p.SupportedCultures, new[] { "en-US", "cs-CZ" }));

        foreach (var section in new[] { "localization", "validation", "preferences", "rules" })
        {
            var toggle = cut.Find($".tm-signing-field-editor-panel__section-toggle[data-section='{section}']");
            toggle.GetAttribute("aria-expanded").Should().Be("true", $"{section} starts expanded");
            toggle.GetAttribute("aria-controls").Should().NotBeNullOrWhiteSpace();
        }

        cut.Find(".tm-signing-field-editor-panel__section-toggle[data-section='validation']").Click();

        cut.Find(".tm-signing-field-editor-panel__section-toggle[data-section='validation']")
            .GetAttribute("aria-expanded").Should().Be("false");
        cut.FindAll(".tm-signing-field-editor-panel__validation-message").Should().BeEmpty();
    }

    [Fact]
    public void FieldEditor_SignatureFormat_TmRadioGroup_MapsToPreferencesFormat()
    {
        SigningField? captured = null;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField(SigningFieldType.Signature))
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, field => captured = field)));

        cut.Find(".tm-signing-field-editor-panel__signature-format").GetAttribute("role").Should().Be("radiogroup");
        cut.FindAll(".tm-signing-field-editor-panel__signature-format input[type='radio']").Should().HaveCount(3);

        cut.FindAll(".tm-signing-field-editor-panel__signature-format input[type='radio']")[1].Change(true);

        captured.Should().NotBeNull();
        captured!.Preferences.Format.Should().Be("typed");
    }

    [Fact]
    public void FieldEditor_RoleSelect_TmSelect_WithColorDot()
    {
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.SubmitterRoles, CreateRoles()));

        cut.Find("select.tm-signing-field-editor-panel__submitter").Should().NotBeNull();
        cut.Find("select.tm-signing-field-editor-panel__submitter").ClassList.Should().Contain("tm-select",
            "the hook class merges with the core select class instead of replacing it");
        var dot = cut.Find(".tm-signing-field-editor-panel__role-dot");
        dot.GetAttribute("style").Should().Contain("--tm-signing-role-color:");
        dot.GetAttribute("aria-hidden").Should().Be("true");
    }

    [Fact]
    public void FieldEditor_ActionsSection_InvokesCopyDeleteCallbacks()
    {
        var copied = false;
        var deleted = false;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.OnCopyRequested, EventCallback.Factory.Create<SigningField>(this, _ => copied = true))
                      .Add(p => p.OnDeleteRequested, EventCallback.Factory.Create<SigningField>(this, _ => deleted = true)));

        cut.Find(".tm-signing-field-editor-panel__actions").Should().NotBeNull();
        cut.Find(".tm-signing-field-editor-panel__copy-field").Click();
        cut.Find(".tm-signing-field-editor-panel__delete-field").Click();

        copied.Should().BeTrue();
        deleted.Should().BeTrue();
    }

    [Fact]
    public void FieldEditor_SelectionSection_CopyPasteDeleteSelection()
    {
        var copied = false;
        var pasted = false;
        var deleted = false;
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, CreateField())
                      .Add(p => p.OnCopySelectionRequested, EventCallback.Factory.Create(this, () => copied = true))
                      .Add(p => p.OnPasteRequested, EventCallback.Factory.Create(this, () => pasted = true))
                      .Add(p => p.OnDeleteSelectionRequested, EventCallback.Factory.Create(this, () => deleted = true)));

        cut.Find(".tm-signing-field-editor-panel__selection").Should().NotBeNull();
        cut.Find(".tm-signing-field-editor-panel__copy-selection").Click();
        cut.Find(".tm-signing-field-editor-panel__paste-selection").Click();
        cut.Find(".tm-signing-field-editor-panel__delete-selection").Click();

        copied.Should().BeTrue();
        pasted.Should().BeTrue();
        deleted.Should().BeTrue();
    }

    [Fact]
    public void FieldEditor_Geometry_Px_OptIn_ConvertsFromNormalizedArea()
    {
        SigningField? captured = null;
        var field = CreateField();
        field.Areas =
        [
            new SigningFieldArea
            {
                Uuid = "area-1",
                Page = 0,
                X = 0.1,
                Y = 0.2,
                Width = 0.3,
                Height = 0.4
            }
        ];
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, field)
                      .Add(p => p.ShowGeometry, true)
                      .Add(p => p.PageWidth, 1000)
                      .Add(p => p.PageHeight, 500)
                      .Add(p => p.FieldChanged, EventCallback.Factory.Create<SigningField>(this, value => captured = value)));

        cut.Find(".tm-signing-field-editor-panel__geometry").Should().NotBeNull();
        cut.Find(".tm-signing-field-editor-panel__geometry-x").GetAttribute("value").Should().Be("100");
        cut.Find(".tm-signing-field-editor-panel__geometry-y").GetAttribute("value").Should().Be("100");
        cut.Find(".tm-signing-field-editor-panel__geometry-width").GetAttribute("value").Should().Be("300");
        cut.Find(".tm-signing-field-editor-panel__geometry-height").GetAttribute("value").Should().Be("200");

        cut.Find(".tm-signing-field-editor-panel__geometry-x").Change("250");

        captured.Should().NotBeNull();
        captured!.Areas.Single().X.Should().BeApproximately(0.25, 0.0001);
    }

    [Fact]
    public void FieldEditor_ReadOnly_LocksEveryEditor()
    {
        var cut = Render<TmSigningFieldEditorPanel>(parameters =>
            parameters.Add(p => p.Field, WithArea(CreateField(SigningFieldType.Signature)))
                      .Add(p => p.ShowGeometry, true)
                      .Add(p => p.PageWidth, 1000)
                      .Add(p => p.PageHeight, 1000)
                      .Add(p => p.ReadOnly, true)
                      .Add(p => p.OnCopyRequested, EventCallback.Factory.Create<SigningField>(this, _ => { }))
                      .Add(p => p.OnDeleteRequested, EventCallback.Factory.Create<SigningField>(this, _ => { })));

        // Phase 35 (SIGNING-LOCKED-FIELDS-READONLY): a text input / textarea / number input locks through
        // `readonly` (readable at full contrast, stays in the Tab order), a select through `aria-readonly`;
        // only a control with no read-only mode (checkbox, radio, colour input) and the action buttons are
        // disabled. The section toggles are view state and stay enabled (nothing to edit in expanding one).
        var controls = cut.FindAll(".tm-signing-field-editor-panel input, .tm-signing-field-editor-panel select, .tm-signing-field-editor-panel textarea, .tm-signing-field-editor-panel button")
            .Where(element => !element.ClassList.Contains("tm-signing-field-editor-panel__section-toggle"))
            .ToList();
        static bool IsTextEditor(AngleSharp.Dom.IElement element)
            => element.TagName.Equals("TEXTAREA", StringComparison.OrdinalIgnoreCase)
               || (element.TagName.Equals("INPUT", StringComparison.OrdinalIgnoreCase)
                   && (element.GetAttribute("type") is null or "text" or "number"));
        static bool IsSelect(AngleSharp.Dom.IElement element)
            => element.TagName.Equals("SELECT", StringComparison.OrdinalIgnoreCase);
        controls.Where(IsTextEditor).Should().NotBeEmpty().And.OnlyContain(element =>
            element.HasAttribute("readonly") && !element.HasAttribute("disabled"));
        controls.Where(IsSelect).Should().NotBeEmpty().And.OnlyContain(element =>
            element.GetAttribute("aria-readonly") == "true" && !element.HasAttribute("disabled"));
        var others = controls.Where(element => !IsTextEditor(element) && !IsSelect(element)).ToList();
        others.Should().NotBeEmpty();
        others.Where(element => !element.HasAttribute("disabled")).Select(element => element.OuterHtml[..Math.Min(160, element.OuterHtml.Length)])
            .Should().BeEmpty("only controls with no read-only mode remain, and they are disabled");
        cut.Find(".tm-signing-field-editor-panel__readonly").HasAttribute("disabled").Should().BeTrue(
            "the field's own Read-only checkbox is part of the lock: a locked panel does not change the flag");
        cut.FindAll(".tm-signing-field-editor-panel__section-toggle").Should().NotBeEmpty()
            .And.OnlyContain(toggle => !toggle.HasAttribute("disabled"));
    }

    [Fact]
    public void FieldEditor_UsesTmComponents_NoNativeInputsExceptColor()
    {
        var source = File.ReadAllText(Path.Combine(
            FindRepositoryRoot(), "src", "Tempo.Blazor.Signing", "Components", "Signing", "TmSigningFieldEditorPanel.razor"));

        Regex.Matches(source, @"<input\b[^>]*>", RegexOptions.IgnoreCase)
            .Select(match => match.Value)
            .Should().OnlyContain(input => input.Contains("type=\"color\"", StringComparison.OrdinalIgnoreCase),
                "SI1: the colour picker is the only native input the inspector may render");
        Regex.IsMatch(source, @"<select\b", RegexOptions.IgnoreCase).Should().BeFalse();
        Regex.IsMatch(source, @"<textarea\b", RegexOptions.IgnoreCase).Should().BeFalse();
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "TempoBlazor.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    private static IReadOnlyList<SigningField> CreateFormulaFields()
    {
        return
        [
            CreateField(SigningFieldType.Number),
            new SigningField
            {
                Uuid = "subtotal",
                Name = "Subtotal",
                Type = SigningFieldType.Number
            }
        ];
    }
}
