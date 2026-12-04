using System.Text.RegularExpressions;
using Tempo.Blazor.Diff;
using Tempo.Blazor.DocumentEditor.Models;

namespace Tempo.Blazor.DocumentEditor.Services;

/// <summary>
/// Creates deterministic word-level diffs for document text.
/// <para>
/// The comparison itself lives in the shared UI-free engine <see cref="TextDiff"/>; this helper is
/// the document-editor façade over it. It keeps the historical segment shape (one segment per run
/// of equal, removed or added tokens) and adds the document-specific plumbing: extracting readable plain
/// text from a snapshot and from a single block.
/// <para>
/// The text of a segment follows the WHITESPACE OF THE SOURCE (decision <c>DE-DIFF-JOIN-FOLLOWS-SOURCE-WHITESPACE</c>): the hunks tile the
/// inputs, so a segment is the exact characters of its hunk with every run of whitespace collapsed to one
/// space and the ends trimmed - never a re-joined token stream with a guessed space ("kůň! contract" stays
/// "kůň! contract", "foo(bar)" stays "foo(bar)"). A shared unchanged run reads as the NEW text.
/// </para>
/// </para>
/// <para>
/// Above <see cref="TextDiffOptions.DefaultMaxTokens"/> tokens per text (or
/// <see cref="TextDiffOptions.DefaultMaxCells"/> table cells) the comparison degrades to line level
/// instead of building an unbounded table, and <see cref="DocumentTextDiffResult.IsDegraded"/> says
/// so, so a caller can present the comparison as coarse rather than as word-level.
/// </para>
/// </summary>
public static class DocumentTextDiffHelper
{
    /// <summary>Diffs old and new text at word/punctuation level.</summary>
    /// <param name="oldText">The original text; <c>null</c> is read as empty.</param>
    /// <param name="newText">The new text; <c>null</c> is read as empty.</param>
    /// <returns>
    /// The ordered segments of the comparison; <see cref="DocumentTextDiffResult.IsDegraded"/> says
    /// whether the engine had to coarsen it to stay within its limits.
    /// </returns>
    public static DocumentTextDiffResult Diff(string? oldText, string? newText)
    {
        var diff = TextDiff.Words(oldText, newText);
        var segments = new List<DocumentTextDiffSegment>(diff.Hunks.Count);

        // Whether the text that came BEFORE the current hunk ended with whitespace, per side: that decides if the first token of the hunk
        // sits directly against the previous one ("there" then ".") or after a gap ("Hello" then "world").
        var oldEndsWithSpace = true;
        var newEndsWithSpace = true;

        foreach (var hunk in diff.Hunks)
        {
            switch (hunk.Kind)
            {
                case TextDiffHunkKind.Equal:
                    // One segment serves both readings: it reads as the new text, and the gap before it is kept when either side had one.
                    Append(segments, DocumentTextDiffSegmentKind.Unchanged, hunk.NewText, oldEndsWithSpace || newEndsWithSpace, diff.IsDegraded);
                    break;

                case TextDiffHunkKind.Delete:
                    Append(segments, DocumentTextDiffSegmentKind.Removed, hunk.OldText, oldEndsWithSpace, diff.IsDegraded);
                    break;

                case TextDiffHunkKind.Insert:
                    Append(segments, DocumentTextDiffSegmentKind.Added, hunk.NewText, newEndsWithSpace, diff.IsDegraded);
                    break;

                default:
                    // A replacement is one decision in the shared engine but two segments here, in
                    // the same order the historical implementation emitted them.
                    Append(segments, DocumentTextDiffSegmentKind.Removed, hunk.OldText, oldEndsWithSpace, diff.IsDegraded);
                    Append(segments, DocumentTextDiffSegmentKind.Added, hunk.NewText, newEndsWithSpace, diff.IsDegraded);
                    break;
            }

            if (hunk.OldText.Length > 0)
            {
                oldEndsWithSpace = char.IsWhiteSpace(hunk.OldText[^1]);
            }

            if (hunk.NewText.Length > 0)
            {
                newEndsWithSpace = char.IsWhiteSpace(hunk.NewText[^1]);
            }
        }

        return new DocumentTextDiffResult
        {
            Segments = segments,
            IsDegraded = diff.IsDegraded
        };
    }

    /// <summary>Extracts readable plain text from a document snapshot.</summary>
    /// <param name="document">The document snapshot; <c>null</c> yields an empty string.</param>
    /// <returns>The block texts joined by the platform line separator.</returns>
    public static string ExtractPlainText(DocumentEditorDocument? document)
    {
        if (document is null)
        {
            return string.Empty;
        }

        return string.Join(Environment.NewLine, document.Blocks
            .OrderBy(block => block.Order)
            .Select(GetBlockText)
            .Where(text => !string.IsNullOrWhiteSpace(text)));
    }

    /// <summary>Extracts readable plain text from a single document block.</summary>
    /// <param name="block">The block to read.</param>
    /// <returns>The block text.</returns>
    public static string ExtractBlockPlainText(DocumentBlock block)
        => GetBlockText(block);

    private static readonly Regex WhitespaceRun = new(@"\s+", RegexOptions.Compiled | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    private static void Append(ICollection<DocumentTextDiffSegment> segments, DocumentTextDiffSegmentKind kind, string hunkText, bool spaceBeforeHunk, bool degraded)
    {
        // A degraded comparison holds LINES: the line text is kept as it is (only the trailing line break goes); a word comparison keeps the source
        // whitespace, collapsed to single spaces and trimmed.
        var text = degraded ? hunkText.TrimEnd('\r', '\n') : Normalize(hunkText);
        if (text.Length == 0)
        {
            return;
        }

        // The first token is separated from the previous segment only when the original had whitespace there: either at the start of this
        // hunk or at the end of the text before it. The very first segment has nothing to attach to.
        var attached = !degraded && segments.Count > 0 && !spaceBeforeHunk && !char.IsWhiteSpace(hunkText[0]);

        segments.Add(new DocumentTextDiffSegment
        {
            Kind = kind,
            Text = text,
            AttachedToPrevious = attached
        });
    }

    private static string Normalize(string text)
        => string.IsNullOrEmpty(text) ? string.Empty : WhitespaceRun.Replace(text, " ").Trim();

    private static string GetBlockText(DocumentBlock block)
    {
        return block.Content switch
        {
            ParagraphBlockContent paragraph => GetInlineText(paragraph.Inlines),
            HeadingBlockContent heading => GetInlineText(heading.Inlines),
            ListBlockContent list => GetInlineText(list.Inlines),
            QuoteBlockContent quote => GetInlineText(quote.Inlines),
            ImageBlockContent image => image.Caption ?? image.AltText ?? image.Url ?? image.AssetId ?? string.Empty,
            PageBreakBlockContent => string.Empty,
            TableBlockContent table => string.Join(" ", table.Rows
                .SelectMany(row => row.Cells)
                .Where(cell => cell.Merge.IsOrigin)
                .SelectMany(cell => cell.Blocks)
                .Select(GetBlockText)
                .Where(text => !string.IsNullOrWhiteSpace(text))),
            _ => string.Empty
        };
    }

    private static string GetInlineText(IEnumerable<InlineContent> inlines)
    {
        return string.Concat(inlines.Select(inline => inline switch
        {
            TextRun run => run.Text,
            TokenRun token => string.IsNullOrWhiteSpace(token.DisplayName) ? token.Key : token.DisplayName,
            DocumentNoteReferenceRun note => note.DisplayMarker ?? note.NoteId,
            _ => string.Empty
        }));
    }
}
