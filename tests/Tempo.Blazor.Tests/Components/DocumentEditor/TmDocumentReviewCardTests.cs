using Bunit;
using FluentAssertions;
using Tempo.Blazor.Components.DocumentEditor;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

/// <summary>The author color of a review card (phase 20): the card hands its author key to the core <c>TmAvatar.ColorKey</c>.</summary>
public class TmDocumentReviewCardTests : LocalizationTestBase
{
    // The colors the card picked itself before the palette moved into TmAvatar; a change here recolors every author in every host.
    [Theory]
    [InlineData("user-1", "tm-avatar-green")]
    [InlineData("user-2", "tm-avatar-purple")]
    [InlineData("a2", "tm-avatar-green")]
    [InlineData("Jan Prochazka", "tm-avatar-pink")]
    public void AuthorColor_IsTheSameAsBeforeTheColorKeyParameter(string authorId, string expectedClass)
    {
        var cut = Render<TmDocumentReviewCard>(p => p
            .Add(c => c.AuthorName, "Someone")
            .Add(c => c.AuthorId, authorId));

        cut.Find(".tm-avatar").ClassList.Should().Contain(expectedClass);
    }

    [Fact]
    public void AuthorColor_FallsBackToTheName_WithoutAnId()
    {
        var byName = Render<TmDocumentReviewCard>(p => p.Add(c => c.AuthorName, "Jan Prochazka"));
        var byId = Render<TmDocumentReviewCard>(p => p.Add(c => c.AuthorName, "x").Add(c => c.AuthorId, "Jan Prochazka"));

        byName.Find(".tm-avatar").ClassList.Should().Equal(byId.Find(".tm-avatar").ClassList);
    }
}
