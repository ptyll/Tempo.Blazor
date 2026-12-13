using Bunit;
using FluentAssertions;
using Tempo.Blazor.Components.NotionEditor.Blocks.Text;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.NotionEditor;

/// <summary>
/// Plan 48c82ec9 Fáze 9 review: the divider is a named group around a visible
/// <c>&lt;hr&gt;</c>, not a <c>role=separator</c> (axe <c>aria-required-attr</c>).
/// </summary>
public sealed class TmNotionDividerBlockAriaTests : LocalizationTestBase
{
    [Fact]
    public void Divider_IsANamedGroup_WithAVisibleRule()
    {
        var cut = Render<TmNotionDividerBlock>();

        var root = cut.Find(".tm-notion-divider-block");
        root.GetAttribute("role").Should().Be("group");
        root.GetAttribute("aria-label").Should().Be("Divider");
        root.HasAttribute("aria-hidden").Should().BeFalse();

        var rule = cut.Find("hr.tm-notion-divider");
        rule.HasAttribute("aria-hidden").Should().BeFalse();
        rule.HasAttribute("role").Should().BeFalse();
    }
}
