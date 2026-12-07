using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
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

    [Fact]
    public void TmAvatar_ImageError_HidesImgAndRendersSameInitialsAsNoSrc()
    {
        string? failed = null;
        var cut = Render<TmAvatar>(p => p
            .Add(c => c.Src, "https://example.com/broken.png")
            .Add(c => c.Name, "Ada Lovelace")
            .Add(c => c.ColorKey, "user-1")
            .Add(c => c.OnImageError, EventCallback.Factory.Create<string>(this, url => failed = url)));

        cut.Find("img").TriggerEvent("onerror", EventArgs.Empty);

        failed.Should().Be("https://example.com/broken.png");
        cut.FindAll("img").Should().BeEmpty("ImageErrorFallback defaults to true: hide the broken img");
        cut.Find(".tm-avatar-fallback").TextContent.Trim().Should().Be("AL");
        ColorClass(cut).Should().Be(ColorClass(Render<TmAvatar>(p => p
            .Add(c => c.Name, "Ada Lovelace")
            .Add(c => c.ColorKey, "user-1"))),
            "the error path must reuse the no-Src initials markup, including ColorKey");
    }

    [Fact]
    public void TmAvatar_ImageError_WithAlt_RendersFallbackAsImgRole()
    {
        var cut = Render<TmAvatar>(p => p
            .Add(c => c.Src, "https://example.com/broken.png")
            .Add(c => c.Name, "Ada Lovelace")
            .Add(c => c.Alt, "Ada Lovelace"));

        cut.Find("img").TriggerEvent("onerror", EventArgs.Empty);

        var fallback = cut.Find(".tm-avatar-fallback");
        fallback.GetAttribute("role").Should().Be("img");
        fallback.GetAttribute("aria-label").Should().Be("Ada Lovelace");
        fallback.TextContent.Trim().Should().Be("AL");
    }

    [Fact]
    public void TmAvatar_NoSrc_Fallback_HasNoImgRoleEvenWithAlt()
    {
        var cut = Render<TmAvatar>(p => p
            .Add(c => c.Name, "Ada Lovelace")
            .Add(c => c.Alt, "Ada Lovelace"));

        var fallback = cut.Find(".tm-avatar-fallback");
        fallback.GetAttribute("role").Should().BeNull();
        fallback.GetAttribute("aria-label").Should().BeNull();
        fallback.TextContent.Trim().Should().Be("AL");
    }

    [Fact]
    public void TmAvatar_StaleOnError_DoesNotLatchCurrentSrc()
    {
        var cut = Render<TmAvatar>(p => p
            .Add(c => c.Src, "https://example.com/a.png")
            .Add(c => c.Name, "Ada Lovelace"));

        cut.Render(p => p
            .Add(c => c.Src, "https://example.com/b.png")
            .Add(c => c.Name, "Ada Lovelace"));

        // The previous img (and its captured renderedSrc) is gone after the re-render.
        // Invoke the stale handler the same way the old @onerror lambda would: with A's URL.
        cut.Instance.HandleImageError("https://example.com/a.png").GetAwaiter().GetResult();
        cut.Render();

        cut.Find("img").GetAttribute("src").Should().Be("https://example.com/b.png",
            "a stale onerror from A must not hide the current B image");
        cut.FindAll(".tm-avatar-fallback").Should().BeEmpty();
    }

    [Fact]
    public void TmAvatar_ImageErrorFallback_False_KeepsTheBrokenImage()
    {
        string? failed = null;
        var cut = Render<TmAvatar>(p => p
            .Add(c => c.Src, "https://example.com/broken.png")
            .Add(c => c.Name, "Ada Lovelace")
            .Add(c => c.ImageErrorFallback, false)
            .Add(c => c.OnImageError, EventCallback.Factory.Create<string>(this, url => failed = url)));

        cut.Find("img").TriggerEvent("onerror", EventArgs.Empty);

        failed.Should().Be("https://example.com/broken.png");
        cut.Find("img").GetAttribute("src").Should().Be("https://example.com/broken.png");
        cut.FindAll(".tm-avatar-fallback").Should().BeEmpty();
    }

    [Fact]
    public void TmAvatar_SrcChange_ResetsErrorState()
    {
        var cut = Render<TmAvatar>(p => p
            .Add(c => c.Src, "https://example.com/broken.png")
            .Add(c => c.Name, "Ada Lovelace"));

        cut.Find("img").TriggerEvent("onerror", EventArgs.Empty);
        cut.FindAll("img").Should().BeEmpty();

        cut.Render(p => p
            .Add(c => c.Src, "https://example.com/ok.png")
            .Add(c => c.Name, "Ada Lovelace"));

        cut.Find("img").GetAttribute("src").Should().Be("https://example.com/ok.png");
        cut.FindAll(".tm-avatar-fallback").Should().BeEmpty();
    }

    [Fact]
    public void TmAvatar_ImageError_NoName_WithAlt_RendersIconFallbackAsImgRole()
    {
        // Fáze 10 (plan bcf58df8): a broken Src with an empty Name used to render NOTHING —
        // the Alt text died with the hidden img. The error path now renders a decorative user
        // icon, named by the Alt.
        var cut = Render<TmAvatar>(p => p
            .Add(c => c.Src, "https://example.com/broken.png")
            .Add(c => c.Alt, "Profile photo of Ada"));

        cut.Find("img").TriggerEvent("onerror", EventArgs.Empty);

        cut.FindAll("img").Should().BeEmpty();
        var fallback = cut.Find(".tm-avatar-fallback.tm-avatar-fallback--icon");
        fallback.GetAttribute("role").Should().Be("img");
        fallback.GetAttribute("aria-label").Should().Be("Profile photo of Ada");
        var icon = fallback.QuerySelector("svg.tm-icon");
        icon.Should().NotBeNull("the fallback paints the decorative user icon");
        icon!.GetAttribute("aria-hidden").Should().Be("true");
        fallback.TextContent.Trim().Should().BeEmpty("no initials without a Name");
    }

    [Fact]
    public void TmAvatar_ImageError_NoName_NoAlt_RendersDecorativeIconFallback()
    {
        var cut = Render<TmAvatar>(p => p
            .Add(c => c.Src, "https://example.com/broken.png"));

        cut.Find("img").TriggerEvent("onerror", EventArgs.Empty);

        var fallback = cut.Find(".tm-avatar-fallback.tm-avatar-fallback--icon");
        fallback.GetAttribute("role").Should().BeNull("without an Alt the fallback is decorative");
        fallback.GetAttribute("aria-label").Should().BeNull();
        fallback.QuerySelector("svg.tm-icon").Should().NotBeNull();
    }

    [Fact]
    public void TmAvatar_ImageError_WhitespaceName_RendersIconFallback()
    {
        var cut = Render<TmAvatar>(p => p
            .Add(c => c.Src, "https://example.com/broken.png")
            .Add(c => c.Name, "   ")
            .Add(c => c.Alt, "Profile photo"));

        cut.Find("img").TriggerEvent("onerror", EventArgs.Empty);

        var fallback = cut.Find(".tm-avatar-fallback.tm-avatar-fallback--icon");
        fallback.GetAttribute("role").Should().Be("img");
        fallback.GetAttribute("aria-label").Should().Be("Profile photo");
    }

    [Fact]
    public void TmAvatar_NoSrc_NoName_KeepsThe216EmptyPath()
    {
        // The no-Src/no-Name path is byte-identical to 2.16: an empty avatar box, no fallback.
        var cut = Render<TmAvatar>(p => p.Add(c => c.Alt, "Profile photo"));

        cut.FindAll("img").Should().BeEmpty();
        cut.FindAll(".tm-avatar-fallback").Should().BeEmpty(
            "without a broken Src there is no error path — the 2.16 empty box stays");
    }

    [Fact]
    public void TmAvatar_ImageError_WithName_KeepsTheInitialsPath()
    {
        var cut = Render<TmAvatar>(p => p
            .Add(c => c.Src, "https://example.com/broken.png")
            .Add(c => c.Name, "Ada Lovelace")
            .Add(c => c.Alt, "Ada Lovelace"));

        cut.Find("img").TriggerEvent("onerror", EventArgs.Empty);

        cut.FindAll(".tm-avatar-fallback--icon").Should().BeEmpty(
            "a Name still wins: the initials fallback is unchanged");
        cut.Find(".tm-avatar-fallback").TextContent.Trim().Should().Be("AL");
    }

    [Fact]
    public void TmAvatar_ImageError_NoName_OptOut_KeepsTheBrokenImage()
    {
        var cut = Render<TmAvatar>(p => p
            .Add(c => c.Src, "https://example.com/broken.png")
            .Add(c => c.Alt, "Profile photo")
            .Add(c => c.ImageErrorFallback, false));

        cut.Find("img").TriggerEvent("onerror", EventArgs.Empty);

        cut.Find("img").GetAttribute("src").Should().Be("https://example.com/broken.png");
        cut.FindAll(".tm-avatar-fallback").Should().BeEmpty();
    }

    [Fact]
    public void TmAvatar_SameSrc_KeepsErrorState()
    {
        var cut = Render<TmAvatar>(p => p
            .Add(c => c.Src, "https://example.com/broken.png")
            .Add(c => c.Name, "Ada Lovelace"));

        cut.Find("img").TriggerEvent("onerror", EventArgs.Empty);
        cut.FindAll("img").Should().BeEmpty();

        cut.Render(p => p
            .Add(c => c.Src, "https://example.com/broken.png")
            .Add(c => c.Name, "Ada Lovelace")
            .Add(c => c.Alt, "Ada"));

        cut.FindAll("img").Should().BeEmpty(
            "OnParametersSet resets only when Src changes (ordinal); a same-URL re-render must not flash the broken img");
        cut.Find(".tm-avatar-fallback").TextContent.Trim().Should().Be("AL");
    }
}
