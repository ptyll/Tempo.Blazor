using FluentAssertions;
using Tempo.Blazor.Demo.Api.Services;
using Tempo.Blazor.DocumentEditor.Models;

namespace Tempo.Blazor.Demo.Api.Tests;

/// <summary>
/// Redesign plan 146c7e1b, phase 26: the server demo store seeds the comments-and-revisions document with the SAME three reviewers as the WASM demo provider (the
/// <c>Tempo.Blazor.Tests</c> <c>DemoRevisionReviewersTests</c> holds the same triple and renders their avatars), so the review cards show three author colors in every host.
/// </summary>
public sealed class DemoDocumentEditorStoreReviewersTests
{
    private static readonly (string Id, string Name)[] ExpectedReviewers =
    [
        ("demo-reviewer", "Demo Reviewer"),
        ("demo-reviewer-alex", "Alex Novak"),
        ("demo-reviewer-jana", "Jana Dvorakova"),
    ];

    [Fact]
    public async Task ApiSeed_HasTheSameThreeReviewers_AsTheSharedUiSeed()
    {
        var loaded = await new DemoDocumentEditorStore().LoadAsync("phase-17-canvas-comments-revisions", new DocumentEditorLoadOptions { IncludeDocument = true });

        loaded.Found.Should().BeTrue();
        loaded.Document!.Revisions.Select(revision => revision.Type).Should().BeEquivalentTo(
            [DocumentRevisionType.Insertion, DocumentRevisionType.Deletion, DocumentRevisionType.Formatting]);
        loaded.Document.Revisions.Select(revision => revision.Author).DistinctBy(author => author.Id)
            .Select(author => (author.Id, author.DisplayName)).Should().BeEquivalentTo(ExpectedReviewers);
    }
}
