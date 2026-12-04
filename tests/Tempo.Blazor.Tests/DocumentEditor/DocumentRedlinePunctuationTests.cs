using FluentAssertions;
using Tempo.Blazor.DocumentEditor.Models;
using Tempo.Blazor.DocumentEditor.Services;

namespace Tempo.Blazor.Tests.DocumentEditor;

/// <summary>
/// Redesign 146c7e1b, phase 20 (fix round): the redline built from a comparison keeps the spaces of the text - the old view of the redline (unchanged +
/// deleted runs) reads the base text and the new view (unchanged + inserted runs) the compared text, byte for byte. The words used to be glued together
/// ("Helloworldthere.") because the builder joined the segment texts without the separators the diff helper had folded away.
/// </summary>
public sealed class DocumentRedlinePunctuationTests
{
    [Theory]
    [InlineData("Hello world.", "Hello there.")]
    [InlineData("Hello.", "Hello there.")]
    [InlineData("Hello there.", "Hello.")]
    [InlineData("Say yes now", "Say no later")]
    [InlineData("One two three", "One three")]
    [InlineData("Hello, world", "Hello, there")]
    public void Redline_OldAndNewView_ReadTheOriginalTexts(string oldText, string newText)
    {
        var result = new DocumentComparisonService().Compare(Document(oldText), Document(newText));

        var redline = new DocumentRedlineBuilder().Build(result);

        var runs = ((ParagraphBlockContent)redline.Blocks.Single().Content).Inlines.OfType<TextRun>().ToList();
        var revisionTypes = redline.Revisions.ToDictionary(r => r.Id, r => r.Type);
        string View(bool old) => string.Concat(runs.Where(run =>
        {
            var revisionId = run.Marks.FirstOrDefault(m => m.Type == InlineMarkType.Revision)?.RevisionId;
            if (revisionId is null)
            {
                return true;
            }

            var type = revisionTypes[revisionId];
            return old ? type == DocumentRevisionType.Deletion : type == DocumentRevisionType.Insertion;
        }).Select(run => run.Text));

        View(old: true).Should().Be(oldText, "the deleted runs and the unchanged text read the base");
        View(old: false).Should().Be(newText, "the inserted runs and the unchanged text read the compared text");
    }

    private static DocumentEditorDocument Document(string text)
    {
        var document = DocumentEditorDocument.Empty("doc-1");
        document.Blocks =
        [
            new DocumentBlock
            {
                Id = "p1",
                Type = DocumentBlockType.Paragraph,
                Order = 0,
                Content = new ParagraphBlockContent { Inlines = [new TextRun { Id = "r1", Text = text }] }
            }
        ];
        return document;
    }
}
