using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Tempo.Blazor.Components.Activity;

namespace Tempo.Blazor.Tests.Activity;

/// <summary>Empty <c>CommentActions</c> row (2.18): a fragment that renders nothing leaves no spaced, empty row behind.</summary>
public partial class TmActivityCommentsTests
{
    [Fact]
    public void CommentActions_FragmentRenderingNothingForAComment_PaintsNoEmptyRow()
    {
        var comments = TwoComments();
        comments[1].CanEdit = false;
        comments[1].CanDelete = false;

        var cut = Render<TmActivityComments>(p => p
            .Add(c => c.Comments, comments)
            .Add(c => c.CommentActions, entry => builder =>
            {
                // Only the first comment gets an action; for Bob the fragment emits nothing.
                if (entry.Id != "c1") return;
                builder.OpenElement(0, "button");
                builder.AddAttribute(1, "type", "button");
                builder.AddAttribute(2, "class", "tm-comment-custom-probe");
                builder.CloseElement();
            }));

        var bob = cut.Find("[data-comment-id='c2']");
        bob.QuerySelector(".tm-comment-actions").Should().BeNull("an empty actions row only adds spacing");
        cut.Find("[data-comment-id='c1']").QuerySelector(".tm-comment-actions__custom .tm-comment-custom-probe")
            .Should().NotBeNull();
    }

    [Fact]
    public void CommentActions_WhitespaceOnlyFragment_CountsAsEmpty()
    {
        var comments = TwoComments();
        comments[1].CanEdit = false;
        comments[1].CanDelete = false;

        var cut = Render<TmActivityComments>(p => p
            .Add(c => c.Comments, comments)
            .Add(c => c.CommentActions, entry => builder => builder.AddContent(0, "  ")));

        cut.Find("[data-comment-id='c2']").QuerySelector(".tm-comment-actions").Should().BeNull();
    }

    [Fact]
    public void CommentActions_FragmentRenderingNothing_KeepsTheBuiltInButtonsRow()
    {
        var cut = Render<TmActivityComments>(p => p
            .Add(c => c.Comments, TwoComments())
            .Add(c => c.CommentActions, entry => builder => { }));

        var alice = cut.Find("[data-comment-id='c1']");
        alice.QuerySelector(".tm-comment-actions .tm-comment-edit-btn").Should().NotBeNull();
        alice.QuerySelector(".tm-comment-actions__custom").Should().BeNull("an empty custom slot is not painted");
    }
}
