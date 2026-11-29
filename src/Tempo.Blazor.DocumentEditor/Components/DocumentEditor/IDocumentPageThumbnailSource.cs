using Microsoft.AspNetCore.Components;

namespace Tempo.Blazor.Components.DocumentEditor;

/// <summary>
/// The producer of the real page thumbnails: whatever can paint a page from the editor's current layout into the empty
/// <c>.tm-document-page-navigator__thumbnail[data-page-index]</c> spans of a page navigator. <see cref="TmDocumentCanvasEngineHost"/>
/// implements it over its engine, so the picture is painted in the browser from the display list and no bitmap crosses the interop.
/// </summary>
public interface IDocumentPageThumbnailSource
{
    /// <summary>
    /// Starts painting the thumbnails of the navigator rooted at <paramref name="navigatorRoot"/>. Attaching the same root again replaces its
    /// session. Returns <c>false</c> when the thumbnails could not be started (the navigator then keeps its placeholder).
    /// </summary>
    /// <param name="navigatorRoot">The navigator's root element.</param>
    Task<bool> AttachPageThumbnailsAsync(ElementReference navigatorRoot);

    /// <summary>Stops painting the navigator rooted at <paramref name="navigatorRoot"/> and gives its canvases back. Idempotent.</summary>
    /// <param name="navigatorRoot">The navigator's root element.</param>
    Task DetachPageThumbnailsAsync(ElementReference navigatorRoot);
}
