namespace Tempo.Blazor.Components.DataDisplay;

/// <summary>
/// Describes one user-driven expansion change of a <see cref="TmAccordionItem"/> inside a
/// <see cref="TmAccordion"/> — raised through <see cref="TmAccordion.OnItemToggled"/> for the
/// clicked item and for every sibling the single mode closes implicitly.
/// </summary>
/// <param name="Key">The item's <see cref="TmAccordionItem.Key"/>, or <c>null</c> for a keyless item.</param>
/// <param name="Expanded">The requested expansion state (<c>false</c> for an implicit sibling close).</param>
/// <param name="Index">The item's index within the accordion in DOM order, also for an item inserted conditionally after the first render. It is captured BEFORE any host callback runs, so a host that removes an item inside <c>OnItemToggled</c> still receives the real index of the toggled item and of every implicitly closed sibling — never <c>-1</c>. The order is read from the browser (<c>compareDocumentPosition</c>) right after the render that may have moved the items, or at the toggle when it is still stale — the host that receives this event is the host that reads it — so a pure re-order of retained keyed items and an item next to a neighbour Blazor does not re-parameterise report their rendered position; without JavaScript (prerender, a closed circuit) the order learned from the render pass is used.</param>
public sealed record AccordionItemToggleEventArgs(string? Key, bool Expanded, int Index);
