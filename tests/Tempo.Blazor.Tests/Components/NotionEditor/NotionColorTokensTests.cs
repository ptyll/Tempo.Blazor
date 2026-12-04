using FluentAssertions;
using Tempo.Blazor.Components.NotionEditor.Services;

namespace Tempo.Blazor.Tests.Components.NotionEditor;

/// <summary>
/// Phase 2 review: a stored colour is a palette name. Legacy hex still maps, unknown values
/// pass through, and the one hex the toolbar may send to <c>execCommand</c> is the allowlisted
/// <see cref="NotionColorTokens.InlineHex"/> pair.
/// </summary>
public sealed class NotionColorTokensTests
{
    [Theory]
    [InlineData("#e03e3e", "red")]
    [InlineData("#E03E3E", "red")]
    [InlineData("#64473a", "brown")]
    [InlineData("#fbe4e4", "red")]
    public void Name_MapsLegacyHex_IgnoringCase(string stored, string name)
    {
        NotionColorTokens.Name(stored).Should().Be(name);
    }

    [Theory]
    [InlineData("red")]
    [InlineData("brown")]
    [InlineData("not-a-colour")]
    public void Name_PassesANameOrUnknownValueThrough(string stored)
    {
        NotionColorTokens.Name(stored).Should().Be(stored);
    }

    [Fact]
    public void Name_Null_StaysNull()
    {
        NotionColorTokens.Name(null).Should().BeNull();
    }

    [Theory]
    [InlineData("brown", false, "#64473a")]
    [InlineData("brown", true, "#e9e5e3")]
    [InlineData("red", false, "#e03e3e")]
    [InlineData("RED", true, "#fbe4e4")]
    public void InlineHex_IsTheAllowlistedLegacyPair(string name, bool background, string hex)
    {
        NotionColorTokens.InlineHex(name, background).Should().Be(hex);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("default")]
    [InlineData("not-a-colour")]
    [InlineData("#e03e3e")]
    public void InlineHex_Unknown_IsNull(string? name)
    {
        NotionColorTokens.InlineHex(name, false).Should().BeNull();
        NotionColorTokens.InlineHex(name, true).Should().BeNull();
    }

    [Theory]
    [InlineData("brown", "var(--tm-notion-option-brown-swatch)")]
    [InlineData("Red", "var(--tm-notion-option-red-swatch)")]
    [InlineData("#e03e3e", "var(--tm-notion-option-red-swatch)")]
    public void OptionSolid_MapsAPaletteNameOrLegacyHex(string stored, string expected)
    {
        NotionColorTokens.OptionSolid(stored).Should().Be(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-colour")]
    [InlineData("#112233")]
    public void OptionSolid_Unknown_FallsBackToPrimary(string? stored)
    {
        NotionColorTokens.OptionSolid(stored).Should().Be("var(--tm-color-primary)");
    }

    // ── Plan 146c7e1b phase 37 — legacy hex → nearest palette name (the editor's dots) ─────

    [Theory]
    [InlineData("green", "green")]
    [InlineData("Red", "red")]
    [InlineData("#e03e3e", "red")]
    [InlineData("#10b981", "green")]   // emerald — the old demo "Low" priority
    [InlineData("#f59e0b", "yellow")]  // amber — the old demo "Medium" priority
    [InlineData("#ef4444", "red")]
    [InlineData("#3b82f6", "blue")]
    [InlineData("#8b5cf6", "purple")]
    [InlineData("#7c3aed", "purple")]
    [InlineData("#ec4899", "pink")]
    [InlineData("#9ca3af", "gray")]
    [InlineData("#d1d5db", "gray")]
    [InlineData("#6b7280", "gray")]
    [InlineData("#abc", "gray")]       // the short form expands (#aabbcc)
    public void NearestName_MapsAPaletteNameOrAnyHexOntoThePalette(string stored, string expected)
    {
        NotionColorTokens.NearestName(stored).Should().Be(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-a-colour")]
    [InlineData("#12")]
    [InlineData("#gggggg")]
    public void NearestName_LeavesAnUnparseableValueAlone(string? stored)
    {
        NotionColorTokens.NearestName(stored).Should().BeNull(
            "only a real hex is mapped; the caller keeps the stored value");
    }

    [Fact]
    public void NearestName_EveryPaletteNameMapsToItself()
    {
        foreach (var name in new[] { "gray", "brown", "orange", "yellow", "green", "blue", "purple", "pink", "red" })
        {
            NotionColorTokens.NearestName(NotionColorTokens.InlineHex(name, background: false))
                .Should().Be(name, "the palette ink hex is the reference point of its own colour");
        }
    }
}
