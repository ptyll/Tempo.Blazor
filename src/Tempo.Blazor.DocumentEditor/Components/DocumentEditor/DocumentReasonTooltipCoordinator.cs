namespace Tempo.Blazor.Components.DocumentEditor;

/// <summary>A disabled editor control whose reason card the coordinator can close (the ribbon's core buttons, the reason proxies, the header's reason buttons).</summary>
internal interface IDocumentReasonCard
{
    /// <summary>Closes the card (a tapped card, its timer included). A card that is showing only because of the pointer or the focus stays as the browser has it.</summary>
    void CloseReason();
}

/// <summary>
/// ONE per editor instance (never static; cascaded from <c>TmDocumentEditor</c>, or created by a standalone ribbon): it keeps the reason cards of the editor from piling up and keeps the
/// dismissing Escape from also running the editor's own Escape handling. Decision DE-RIBBON-DISABLED-REASON-ACCESSIBLE.
/// </summary>
/// <remarks>
/// <b>One tapped card at a time:</b> revealing a card closes the previous one (and cancels its timer), whichever surface it sits on - the ribbon or the header.
/// <b>Escape:</b> the Escape that dismisses a showing card marks the guard; the toolbar's and the editor's own Escape handlers (reached afterwards by the bubbling keydown) skip that one
/// keydown. The mark expires after a moment, so an Escape that never reached a consumer cannot swallow a later one. No other key is ever consumed.
/// </remarks>
internal sealed class DocumentReasonTooltipCoordinator
{
    private static readonly long EscapeWindowMilliseconds = 400;

    private IDocumentReasonCard? _active;
    private long? _escapeMarkedAt;

    /// <summary>A card was revealed (tapped): the previous one closes.</summary>
    public void Activate(IDocumentReasonCard card)
    {
        if (!ReferenceEquals(_active, card))
        {
            _active?.CloseReason();
        }

        _active = card;
    }

    /// <summary>The card went away (the control was disposed).</summary>
    public void Release(IDocumentReasonCard card)
    {
        if (ReferenceEquals(_active, card))
        {
            _active = null;
        }
    }

    /// <summary>An Escape just dismissed a showing card.</summary>
    public void MarkEscapeConsumed() => _escapeMarkedAt = Environment.TickCount64;

    /// <summary>Whether the keydown being dispatched is the Escape that dismissed a card (does not clear: the toolbar and the editor both look).</summary>
    public bool IsEscapeConsumed => _escapeMarkedAt is { } markedAt && Environment.TickCount64 - markedAt < EscapeWindowMilliseconds;

    /// <summary>The outermost consumer (the editor): reads and clears the mark.</summary>
    public bool TryConsumeEscape()
    {
        var consumed = IsEscapeConsumed;
        _escapeMarkedAt = null;
        return consumed;
    }
}
