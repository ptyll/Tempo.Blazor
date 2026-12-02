namespace Tempo.Blazor.Components.DocumentEditor;

// The inline model of a footnote / endnote the canvas engine reports to the host (redesign plan 146c7e1b, phase 50, decision DE-REFLOW-NOTES-RICH-INLINE). It is structured data, never
// markup: TmDocumentNotePopover renders it with components, so a note can carry emphasis and hyperlinks without any raw HTML reaching the page.

/// <summary>One block of a note: its paragraphs (the engine reports one paragraph per block that holds text).</summary>
public sealed record DocumentNoteInlineBlock
{
    /// <summary>The paragraphs of the block, in reading order.</summary>
    public List<DocumentNoteInlineParagraph> Paragraphs { get; init; } = [];
}

/// <summary>One paragraph of a note: a sequence of formatted runs.</summary>
public sealed record DocumentNoteInlineParagraph
{
    /// <summary>The runs of the paragraph, in reading order.</summary>
    public List<DocumentNoteInlineRun> Runs { get; init; } = [];
}

/// <summary>A run of note text with uniform inline formatting. A field or a token is already resolved to its display text.</summary>
public sealed record DocumentNoteInlineRun
{
    /// <summary>The text of the run (never markup: it is rendered encoded).</summary>
    public string Text { get; init; } = string.Empty;

    /// <summary>Bold (<c>&lt;strong&gt;</c>).</summary>
    public bool Bold { get; init; }

    /// <summary>Italic (<c>&lt;em&gt;</c>).</summary>
    public bool Italic { get; init; }

    /// <summary>Underline (<c>&lt;u&gt;</c>).</summary>
    public bool Underline { get; init; }

    /// <summary>Strikethrough (<c>&lt;s&gt;</c>).</summary>
    public bool Strike { get; init; }

    /// <summary>The vertical position: <c>superscript</c> (<c>&lt;sup&gt;</c>), <c>subscript</c> (<c>&lt;sub&gt;</c>) or null for the baseline.</summary>
    public string? Script { get; init; }

    /// <summary>A monospaced run (<c>&lt;code&gt;</c>).</summary>
    public bool Code { get; init; }

    /// <summary>The hyperlink target, or null. The host still applies its own allow-list (<see cref="DocumentNoteInlineLinks.IsSafeHref(string?)"/>) before it renders an anchor, and renders <see cref="DocumentNoteInlineLinks.Normalize(string?)"/> of it.</summary>
    public string? Href { get; init; }
}

/// <summary>
/// The URL allow-list of the hyperlinks of a note (decision <c>DE-REFLOW-NOTES-RICH-INLINE</c>). The JS twin is <c>isSafeNoteHref</c> / <c>normalizeNoteHref</c> in <c>layout/reflow-notes.mjs</c>;
/// both are tested against the same vectors (<c>tests/TestData/document-editor/note-href-vectors.json</c>).
/// </summary>
public static class DocumentNoteInlineLinks
{
    /// <summary>
    /// The href a note emits: ASCII C0 controls and spaces (up to U+0020) stripped at BOTH ends, like the URL parser of a browser does, and nothing else - never Unicode whitespace (a no-break
    /// space, a byte order mark and U+0085 stay, so they cannot hide a scheme from the allow-list). Null becomes an empty string.
    /// </summary>
    public static string Normalize(string? href)
    {
        if (href is null)
        {
            return string.Empty;
        }

        var start = 0;
        var end = href.Length;
        while (start < end && href[start] <= ' ')
        {
            start++;
        }

        while (end > start && href[end - 1] <= ' ')
        {
            end--;
        }

        return href[start..end];
    }

    /// <summary>
    /// Whether a hyperlink of a note may become an anchor: http, https, mailto, tel and relative references (a path, a query or a fragment). Everything else - <c>javascript:</c>, <c>data:</c>,
    /// <c>file:</c>, a protocol-relative <c>//host</c>, a scheme with a space or a control character inside, a backslash, DEL - renders as text without an anchor. The value is judged after
    /// <see cref="Normalize"/>; render the normalized value.
    /// </summary>
    public static bool IsSafeHref(string? href)
    {
        var value = Normalize(href);
        if (value.Length == 0 || value.StartsWith("//", StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var character in value)
        {
            if (character <= ' ' || character == '\u007f' || character == '\\')
            {
                return false;
            }
        }

        if (value[0] is '/' or '#' or '?')
        {
            return true;
        }

        var colon = value.IndexOf(':');
        var delimiter = value.IndexOfAny(['/', '?', '#']);
        if (colon < 0 || (delimiter >= 0 && delimiter < colon))
        {
            return true;
        }

        var scheme = value[..colon];
        return scheme.Equals("http", StringComparison.OrdinalIgnoreCase)
            || scheme.Equals("https", StringComparison.OrdinalIgnoreCase)
            || scheme.Equals("mailto", StringComparison.OrdinalIgnoreCase)
            || scheme.Equals("tel", StringComparison.OrdinalIgnoreCase);
    }
}
