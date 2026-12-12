using Tempo.Blazor.Abstractions.Layout;

namespace Tempo.Blazor.Components.Overlay;

/// <summary>Preferred side of the anchor a <see cref="TmOverlayPanel"/> opens on.</summary>
public enum OverlayPlacement
{
    /// <summary>Below the anchor (flips above when there is not enough room).</summary>
    Bottom,

    /// <summary>Above the anchor (flips below when there is not enough room).</summary>
    Top,

    /// <summary>To the left of the anchor (flips right when there is not enough room).</summary>
    Left,

    /// <summary>To the right of the anchor (flips left when there is not enough room).</summary>
    Right
}

/// <summary>Cross-axis alignment of a <see cref="TmOverlayPanel"/> against its anchor.</summary>
public enum OverlayAlign
{
    /// <summary>Panel start edge aligns with the anchor start edge (left edge for top/bottom placement).</summary>
    Start,

    /// <summary>Panel is centred on the anchor on the cross axis.</summary>
    Center,

    /// <summary>Panel end edge aligns with the anchor end edge (right edge for top/bottom placement).</summary>
    End
}

/// <summary>
/// How an anchored panel (<see cref="TmOverlayPanel"/>, <c>TmDropdown</c>, <c>TmPopover</c>) presents
/// itself on a narrow viewport: the floating popover anchored to the trigger, or a bottom sheet.
/// </summary>
public enum PanelPresentation
{
    /// <summary>The anchored floating panel, at every viewport width.</summary>
    Popover,

    /// <summary>A content-height bottom sheet with a title and a Done action.</summary>
    Sheet,

    /// <summary>
    /// Follows the viewport scope: a bottom sheet on a mobile viewport, the anchored popover
    /// otherwise. With no viewport scope the panel stays unmounted until the first probe
    /// measurement or a 200 ms fallback to <c>InitialMode</c>, so Auto never flashes the
    /// guessed presentation. This is overlay Auto, not <see cref="TmLayoutMode.Auto"/>
    /// (container measure).
    /// </summary>
    Auto
}
