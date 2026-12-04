namespace Tempo.Blazor.Components.DocumentEditor;

/// <summary>How the page navigator pictures a page (Fáze 16 of the DocumentEditor redesign).</summary>
public enum DocumentPageThumbnailMode
{
    /// <summary>
    /// The default: every page of the navigator shows a scaled-down picture of the real page. It is painted lazily (only the pages near the
    /// navigator's viewport), from the engine's display list, a couple of pages per idle frame, and repainted only for the pages that changed.
    /// </summary>
    Auto = 0,

    /// <summary>
    /// A static paper placeholder: no canvas, no observers, nothing painted. For hosts that open giant documents and would rather not spend the
    /// painting. The page buttons, their "Page N of M" names, the active-page marker and the keyboard (one roving tab stop, arrow keys, Home / End) are
    /// unchanged: only the keys part of the navigator module is attached.
    /// </summary>
    Placeholder = 1
}
