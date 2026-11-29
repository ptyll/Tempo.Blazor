using FluentAssertions;
using Tempo.Blazor.DocumentEditor.Models;
using Tempo.Blazor.DocumentEditor.Services;

namespace Tempo.Blazor.Tests.DocumentEditor;

public sealed class DocumentTextDiffHelperTests
{
    [Fact]
    public void Diff_DetectsAddedText()
    {
        var diff = DocumentTextDiffHelper.Diff("Smlouva je platná", "Smlouva je dnes platná");

        diff.Segments.Should().Contain(segment =>
            segment.Kind == DocumentTextDiffSegmentKind.Added && segment.Text == "dnes");
    }

    [Fact]
    public void Diff_DetectsDeletedText()
    {
        var diff = DocumentTextDiffHelper.Diff("Smlouva je stále platná", "Smlouva je platná");

        diff.Segments.Should().Contain(segment =>
            segment.Kind == DocumentTextDiffSegmentKind.Removed && segment.Text == "stále");
    }

    [Fact]
    public void Diff_DetectsChangedTextAsRemovalAndAddition()
    {
        var diff = DocumentTextDiffHelper.Diff("Klient zaplatí 1000 Kč", "Klient zaplatí 1200 Kč");

        diff.Segments.Should().Contain(segment =>
            segment.Kind == DocumentTextDiffSegmentKind.Removed && segment.Text == "1000");
        diff.Segments.Should().Contain(segment =>
            segment.Kind == DocumentTextDiffSegmentKind.Added && segment.Text == "1200");
    }

    [Fact]
    public void Diff_IsStableForCzechText()
    {
        var diff = DocumentTextDiffHelper.Diff("Příliš žluťoučký kůň úpěl", "Příliš žluťoučký kůň hlasitě úpěl");

        diff.Segments.Select(segment => $"{segment.Kind}:{segment.Text}")
            .Should().Equal(
                "Unchanged:Příliš žluťoučký kůň",
                "Added:hlasitě",
                "Unchanged:úpěl");
    }

    [Fact]
    public void Diff_MarksAChangedWordFollowedByAFullStop_AsAttachedToIt()
    {
        var diff = DocumentTextDiffHelper.Diff("Hello world.", "Hello there.");

        diff.Segments.Select(segment => $"{segment.Kind}:{segment.Text}:{segment.AttachedToPrevious}").Should().Equal(
            "Unchanged:Hello:False",
            "Removed:world:False",
            "Added:there:False",
            "Unchanged:.:True");
    }

    [Theory]
    [InlineData("Hello world.", "Hello there.")]
    [InlineData("Shipped 5 days ago!", "Shipped 7 days ago!")]
    [InlineData("Hello, world", "Hello, there")]
    public void Diff_LaidOut_NeverPutsASpaceBeforePunctuation_AfterAChangedWord(string oldText, string newText)
    {
        var diff = DocumentTextDiffHelper.Diff(oldText, newText);

        // Laying one side out with the renderer's rule (a space unless AttachedToPrevious) gives that side's own text back.
        Layout(diff, DocumentTextDiffSegmentKind.Removed).Should().Be(oldText);
        Layout(diff, DocumentTextDiffSegmentKind.Added).Should().Be(newText);
    }

    [Fact]
    public void Diff_SeparatesTwoChangedWords_ThatHadASpaceBetweenThem()
    {
        var diff = DocumentTextDiffHelper.Diff("Say yes now", "Say no later");

        Layout(diff, DocumentTextDiffSegmentKind.Added).Should().Be("Say no later");
        Layout(diff, DocumentTextDiffSegmentKind.Removed).Should().Be("Say yes now");
    }

    [Fact]
    public void Diff_FirstSegment_IsNeverAttached()
    {
        DocumentTextDiffHelper.Diff(".", "!").Segments.First().AttachedToPrevious.Should().BeFalse();
    }

        // How TmDocumentDiffViewer lays one side out: the segments of that side, a space between two of them unless the second is attached.
    private static string Layout(DocumentTextDiffResult diff, DocumentTextDiffSegmentKind side)
    {
        var builder = new System.Text.StringBuilder();
        var first = true;
        foreach (var segment in diff.Segments.Where(segment => segment.Kind is DocumentTextDiffSegmentKind.Unchanged || segment.Kind == side))
        {
            if (!first && !segment.AttachedToPrevious)
            {
                builder.Append(' ');
            }

            first = false;
            builder.Append(segment.Text);
        }

        return builder.ToString();
    }
}
