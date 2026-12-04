namespace Tempo.Blazor.Components.Toolbar;

/// <summary>A disabled toolbar control whose tapped reason card the <see cref="TmToolbar"/> can close (a <see cref="TmToolbarButton"/> or a <see cref="TmToolbarReasonProxy"/>).</summary>
internal interface IToolbarReasonCard
{
    /// <summary>Closes the card a tap opened (its timer included). A card that shows only because of the pointer or the focus stays as the browser has it.</summary>
    void CloseReason();
}
