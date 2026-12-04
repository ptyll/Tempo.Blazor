namespace Tempo.Blazor.Components.DocumentEditor;

/// <summary>
/// How a document is shown by default on a phone layout (decision <c>DE-PHONE-READING-REFLOW</c>). Only the DEFAULT is chosen here: the reader can always change it with the
/// zoom pill (Fit text to screen / Fit page / Fit text column / 100 %), and the document model, its page settings, the export and the print stay the paged A4 page in both modes.
/// </summary>
public enum DocumentPhoneReadingMode
{
    /// <summary>The text is laid out at the width of the column (the reading reflow): one text column, the body text at least 16 CSS pixels (at most 1.25 times the document's own size) and no sideways scrolling. Footnotes and endnotes close the galley as a notes block and open from their reference marker; headers and footers are NOT shown (Fit page shows them - the hint is the localized <c>TmDocumentEditor_ReflowHeadersHint</c>). The default.</summary>
    Reflow,

    /// <summary>The A4 page is fitted to the column (about 0.4 on a 390 px phone), the behaviour before the reading reflow existed; the reader reaches a readable size with the zoom pill or a pinch.</summary>
    FitPage
}
