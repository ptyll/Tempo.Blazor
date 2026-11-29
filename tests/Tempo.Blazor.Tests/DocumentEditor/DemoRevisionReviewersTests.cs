using System.Text.RegularExpressions;
using Bunit;
using FluentAssertions;
using Tempo.Blazor.Components.Avatars;
using Tempo.Blazor.Demo.Services;
using Tempo.Blazor.DocumentEditor.Models;

namespace Tempo.Blazor.Tests.DocumentEditor;

/// <summary>
/// Redesign plan 146c7e1b, phase 26: the comments-and-revisions demo document is reviewed by three authors, so the review cards show three avatar colors. The avatar color is
/// the REAL <c>TmAvatar</c> <c>ColorKey</c> rendering of each author id (not a restated hash). The server demo store seeds the same document with the same triple
/// (<c>Demo.Api.Tests</c> pins that side).
/// </summary>
public sealed class DemoRevisionReviewersTests : Tempo.Blazor.Tests.Localization.LocalizationTestBase
{
    /// <summary>The (id, name) triple both demo seeds use; the Api store test holds the same literal.</summary>
    internal static readonly (string Id, string Name)[] ExpectedReviewers =
    [
        ("demo-reviewer", "Demo Reviewer"),
        ("demo-reviewer-alex", "Alex Novak"),
        ("demo-reviewer-jana", "Jana Dvorakova"),
    ];

    [Fact]
    public void SharedUiSeed_HasThreeReviewers_WithThreeDistinctAvatarColors()
    {
        var document = new DemoDocumentEditorProvider().SeedCanvasCommentsRevisionsDocument("phase-26-reviewers");

        document.Revisions.Select(revision => revision.Type).Should().BeEquivalentTo(
            [DocumentRevisionType.Insertion, DocumentRevisionType.Deletion, DocumentRevisionType.Formatting]);
        var authors = document.Revisions.Select(revision => revision.Author).DistinctBy(author => author.Id).ToList();
        authors.Select(author => (author.Id, author.DisplayName)).Should().BeEquivalentTo(ExpectedReviewers);

        // each author rendered the way the review card renders it: TmAvatar with ColorKey = the author id
        var colors = authors
            .Select(author => Regex.Match(Render<TmAvatar>(parameters => parameters
                .Add(p => p.Name, author.DisplayName)
                .Add(p => p.ColorKey, author.Id)).Markup, @"tm-avatar-(blue|pink|green|purple|orange|red|gray)").Value)
            .ToList();
        colors.Should().OnlyHaveUniqueItems("a collision would make two reviewers look like one: " + string.Join(", ", colors));
    }
}
