namespace Tempo.Blazor.Components.DataDisplay;

/// <summary>
/// Describes one user-driven expansion change of a <see cref="TmAccordionItem"/> inside a
/// <see cref="TmAccordion"/> — raised through <see cref="TmAccordion.OnItemToggled"/> for the
/// clicked item and for every sibling the single mode closes implicitly.
/// </summary>
/// <param name="Key">The item's <see cref="TmAccordionItem.Key"/>, or <c>null</c> for a keyless item.</param>
/// <param name="Expanded">The requested expansion state (<c>false</c> for an implicit sibling close).</param>
/// <param name="Index">The item's index within the accordion in DOM order, also for an item inserted conditionally after the first render. It is captured BEFORE any host callback runs, so a host that removes an item inside <c>OnItemToggled</c> still receives the real index of the toggled item and of every implicitly closed sibling — never <c>-1</c>. An item that Blazor does not re-parameterise (no body content, no callbacks, unchanged primitives) keeps its previous position until a neighbour is re-parameterised.</param>
public sealed record AccordionItemToggleEventArgs(string? Key, bool Expanded, int Index);
