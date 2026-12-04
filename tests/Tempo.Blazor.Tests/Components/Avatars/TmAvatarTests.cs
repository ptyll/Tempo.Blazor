using Bunit;
using FluentAssertions;
using Tempo.Blazor.Components.Avatars;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.Avatars;

/// <summary>TDD tests for TmAvatar.</summary>
public class TmAvatarTests : LocalizationTestBase
{
    [Fact]
    public void TmAvatar_Has_Base_CssClass()
    {
        var cut = Render<TmAvatar>();
        cut.Find("div").ClassList.Should().Contain("tm-avatar");
    }

    [Theory]
    [InlineData(AvatarSize.Xs,  "tm-avatar-xs")]
    [InlineData(AvatarSize.Sm,  "tm-avatar-sm")]
    [InlineData(AvatarSize.Md,  "tm-avatar-md")]
    [InlineData(AvatarSize.Lg,  "tm-avatar-lg")]
    [InlineData(AvatarSize.Xl,  "tm-avatar-xl")]
    [InlineData(AvatarSize.Xxl, "tm-avatar-2xl")]
    public void TmAvatar_Applies_Size_CssClass(AvatarSize size, string expectedClass)
    {
        var cut = Render<TmAvatar>(p => p.Add(c => c.Size, size));
        cut.Find("div.tm-avatar").ClassList.Should().Contain(expectedClass);
    }

    [Fact]
    public void TmAvatar_Default_Size_Is_Md()
    {
        var cut = Render<TmAvatar>();
        cut.Find("div").ClassList.Should().Contain("tm-avatar-md");
    }

    [Theory]
    [InlineData(AvatarShape.Circle, "tm-avatar-circle")]
    [InlineData(AvatarShape.Square, "tm-avatar-square")]
    public void TmAvatar_Applies_Shape_CssClass(AvatarShape shape, string expectedClass)
    {
        var cut = Render<TmAvatar>(p => p.Add(c => c.Shape, shape));
        cut.Find("div.tm-avatar").ClassList.Should().Contain(expectedClass);
    }

    [Fact]
    public void TmAvatar_Default_Shape_Is_Circle()
    {
        var cut = Render<TmAvatar>();
        cut.Find("div").ClassList.Should().Contain("tm-avatar-circle");
    }

    [Fact]
    public void TmAvatar_With_Src_Renders_Image()
    {
        var cut = Render<TmAvatar>(p => p
            .Add(c => c.Src, "https://example.com/avatar.jpg")
            .Add(c => c.Alt, "User"));

        var img = cut.Find("img");
        img.Should().NotBeNull();
        img.GetAttribute("src").Should().Contain("example.com");
    }

    [Fact]
    public void TmAvatar_With_Name_No_Src_Renders_Initials()
    {
        var cut = Render<TmAvatar>(p => p.Add(c => c.Name, "John Doe"));

        cut.FindAll("img").Should().BeEmpty();
        cut.Find(".tm-avatar-fallback").TextContent.Trim().Should().Be("JD");
    }

    [Fact]
    public void TmAvatar_Single_Word_Name_Uses_First_Letter()
    {
        var cut = Render<TmAvatar>(p => p.Add(c => c.Name, "Alice"));
        cut.Find(".tm-avatar-fallback").TextContent.Trim().Should().Be("A");
    }

    [Theory]
    [InlineData(AvatarColor.Gray, "tm-avatar-gray")]
    [InlineData(AvatarColor.Red, "tm-avatar-red")]
    [InlineData(AvatarColor.Orange, "tm-avatar-orange")]
    [InlineData(AvatarColor.Green, "tm-avatar-green")]
    [InlineData(AvatarColor.Blue, "tm-avatar-blue")]
    [InlineData(AvatarColor.Purple, "tm-avatar-purple")]
    [InlineData(AvatarColor.Pink, "tm-avatar-pink")]
    public void TmAvatar_Applies_Color_CssClass(AvatarColor color, string expectedClass)
    {
        var cut = Render<TmAvatar>(p => p
            .Add(c => c.Name, "Ada Lovelace")
            .Add(c => c.Color, color));

        cut.Find("div.tm-avatar").ClassList.Should().Contain(expectedClass);
    }

    [Fact]
    public void TmAvatar_Default_Color_Is_Gray()
    {
        var cut = Render<TmAvatar>(p => p.Add(c => c.Name, "Ada"));

        cut.Find("div.tm-avatar").ClassList.Should().Contain("tm-avatar-gray");
    }

    [Fact]
    public void TmAvatar_No_Src_No_Name_Shows_Placeholder()
    {
        var cut = Render<TmAvatar>();
        // Should render without error (no img, no initials)
        cut.FindAll("img").Should().BeEmpty();
    }

    // The colour table and hash TmDocumentReviewCard used before ColorKey moved into the core (phase 20): kept verbatim here so a change of
    // either one shows up as a different author colour.
    private static readonly AvatarColor[] LegacyReviewCardPalette =
    [
        AvatarColor.Blue, AvatarColor.Pink, AvatarColor.Green, AvatarColor.Purple, AvatarColor.Orange, AvatarColor.Red
    ];

    private static AvatarColor LegacyReviewCardColor(string key)
    {
        if (string.IsNullOrEmpty(key)) return AvatarColor.Gray;
        var hash = 17;
        foreach (var ch in key) hash = unchecked(hash * 31 + ch);
        return LegacyReviewCardPalette[(hash & int.MaxValue) % LegacyReviewCardPalette.Length];
    }

    private static string ColorClass(IRenderedComponent<TmAvatar> cut)
        => cut.Find("div.tm-avatar").ClassList.Single(c => c.StartsWith("tm-avatar-")
            && c is not ("tm-avatar-xs" or "tm-avatar-sm" or "tm-avatar-md" or "tm-avatar-lg" or "tm-avatar-xl" or "tm-avatar-2xl"
                or "tm-avatar-circle" or "tm-avatar-square"));

    [Theory]
    [InlineData("user-1")]
    [InlineData("user-2")]
    [InlineData("Ada Lovelace")]
    [InlineData("alice@example.com")]
    [InlineData("a")]
    [InlineData("\u010cesk\u00fd Autor")]
    [InlineData("00000000-0000-0000-0000-000000000001")]
    [InlineData("author-with-a-very-long-identifier-that-overflows-the-int-hash-many-times-over")]
    public void TmAvatar_ColorKey_MatchesTheLegacyReviewCardPalette(string key)
    {
        var cut = Render<TmAvatar>(p => p.Add(c => c.Name, "X").Add(c => c.ColorKey, key));

        ColorClass(cut).Should().Be($"tm-avatar-{LegacyReviewCardColor(key).ToString().ToLowerInvariant()}");
    }

    [Fact]
    public void TmAvatar_ColorKey_IsDeterministic_AcrossRenders()
    {
        var first = ColorClass(Render<TmAvatar>(p => p.Add(c => c.ColorKey, "stable-key")));
        var second = ColorClass(Render<TmAvatar>(p => p.Add(c => c.ColorKey, "stable-key")));

        second.Should().Be(first);
    }

    [Fact]
    public void TmAvatar_ColorKey_SpreadsKeysOverMoreThanOneColour()
    {
        var colours = Enumerable.Range(0, 40)
            .Select(i => ColorClass(Render<TmAvatar>(p => p.Add(c => c.ColorKey, $"author-{i}"))))
            .Distinct()
            .ToList();

        colours.Count.Should().BeGreaterThan(3);
        colours.Should().NotContain("tm-avatar-gray");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void TmAvatar_EmptyColorKey_KeepsTheColorParameter(string? key)
    {
        var cut = Render<TmAvatar>(p => p.Add(c => c.ColorKey, key));

        ColorClass(cut).Should().Be("tm-avatar-gray");
    }

    [Theory]
    [InlineData(AvatarColor.Gray)]
    [InlineData(AvatarColor.Red)]
    [InlineData(AvatarColor.Purple)]
    public void TmAvatar_ExplicitColor_WinsOverColorKey(AvatarColor color)
    {
        var cut = Render<TmAvatar>(p => p
            .Add(c => c.ColorKey, "user-1")
            .Add(c => c.Color, color));

        ColorClass(cut).Should().Be($"tm-avatar-{color.ToString().ToLowerInvariant()}");
    }

    // A re-render that carries only SOME parameters (a hand-built ParameterView, bUnit's partial render) must not forget an explicit Color: it keeps winning
    // over ColorKey until the instance is gone.
    [Fact]
    public void TmAvatar_ExplicitColor_StillWins_AfterAPartialParameterUpdate()
    {
        var cut = Render<TmAvatar>(p => p
            .Add(c => c.Name, "Ada")
            .Add(c => c.ColorKey, "user-1")
            .Add(c => c.Color, AvatarColor.Red));
        ColorClass(cut).Should().Be("tm-avatar-red");

        cut.Render(p => p.Add(c => c.Name, "Ada Lovelace"));

        ColorClass(cut).Should().Be("tm-avatar-red", "the update did not mention Color, which the host had pinned");
    }

    [Fact]
    public void TmAvatar_ColorKey_AloneStaysAutomatic_AfterAPartialParameterUpdate()
    {
        var cut = Render<TmAvatar>(p => p.Add(c => c.Name, "Ada").Add(c => c.ColorKey, "user-1"));
        var before = ColorClass(cut);

        cut.Render(p => p.Add(c => c.Name, "Ada Lovelace"));

        ColorClass(cut).Should().Be(before);
        before.Should().NotBe("tm-avatar-gray");
    }
}
