using System.ComponentModel;
using Microsoft.AspNetCore.Components.Web;

namespace Tempo.Blazor.Components.Toolbar;

/// <summary>
/// The show / dismiss state of the reason tooltip of a disabled toolbar control (<see cref="TmToolbarButton.DisabledReason"/>, <see cref="TmToolbarReasonProxy"/>), shared by both and by the
/// DocumentEditor's header reason buttons (decision TOOLBAR-REASON-STATE-SHARED) so they cannot drift: the card opens on keyboard focus, on hover and on a tap (a touch has neither), and
/// the first Escape dismisses it without moving the focus (WCAG 1.4.13). The CSS paints the card; this only decides WHEN it is visible, so Escape can be reported exactly while the card is up.
/// </summary>
/// <remarks>
/// Infrastructure of the library's own components, hidden from editor completion: it is public only because the DocumentEditor is another assembly. It is still shipped surface, so it stays
/// under semantic versioning. Host applications have no reason to use it.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class ToolbarReasonTooltipState : IDisposable
{
    /// <summary>How long a tapped reason stays open (a touch has no hover or focus to hold it).</summary>
    internal static readonly TimeSpan TapDuration = TimeSpan.FromSeconds(4);

    private readonly Action _invalidate;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the state on the system clock.</summary>
    /// <param name="invalidate">Called when the state changes without a user event (a tapped card timing out), so the owner can re-render.</param>
    public ToolbarReasonTooltipState(Action invalidate) : this(invalidate, TimeProvider.System)
    {
    }

    /// <summary>Creates the state on the given clock (a test passes a fake one to run the tap timer without waiting).</summary>
    /// <param name="invalidate">Called when the state changes without a user event (a tapped card timing out), so the owner can re-render.</param>
    /// <param name="timeProvider">The clock that times the tapped card out.</param>
    public ToolbarReasonTooltipState(Action invalidate, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(invalidate);
        ArgumentNullException.ThrowIfNull(timeProvider);
        _invalidate = invalidate;
        _timeProvider = timeProvider;
    }

    private CancellationTokenSource? _timer;

    /// <summary>A tap (or Enter / Space) opened the card and its timer has not run out.</summary>
    public bool Open { get; private set; }

    /// <summary>Escape dismissed the card; the next focus / hover (after a blur / leave) brings it back.</summary>
    public bool Dismissed { get; private set; }

    /// <summary>The control has keyboard focus (and has not blurred since).</summary>
    public bool Focused { get; private set; }

    /// <summary>The pointer is over the control (and has not left since).</summary>
    public bool Hovered { get; private set; }

    /// <summary>Whether the card is showing right now.</summary>
    public bool Visible => !Dismissed && (Open || Focused || Hovered);

    /// <summary>A tap (or Enter / Space) on the disabled control shows the card for a moment.</summary>
    public void Reveal()
    {
        Dismissed = false;
        Open = true;
        _timer?.Cancel();
        _timer?.Dispose();
        var timer = _timer = new CancellationTokenSource();
        _ = HideLaterAsync(timer.Token);
    }

    private async Task HideLaterAsync(CancellationToken token)
    {
        try
        {
            await Task.Delay(TapDuration, _timeProvider, token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        Open = false;
        _invalidate();
    }

    /// <summary>The control received focus.</summary>
    public void OnFocus() => Focused = true;

    /// <summary>The control lost focus; a dismissed card is re-armed for the next focus.</summary>
    public void OnBlur()
    {
        Focused = false;
        Dismissed = false;
    }

    /// <summary>The pointer entered the control.</summary>
    public void OnEnter() => Hovered = true;

    /// <summary>The pointer left the control; a dismissed card is re-armed. A TAPPED card keeps its own ~4 s (a touch fires a synthetic mouseleave right after the tap, which must not close it).</summary>
    public void OnLeave()
    {
        Hovered = false;
        Dismissed = false;
    }

    /// <summary>Escape dismisses the card while it shows (no other key does anything). Returns whether THIS keydown dismissed a card.</summary>
    public bool OnKeyDown(KeyboardEventArgs args)
    {
        if (args.Key == "Escape" && !args.CtrlKey && !args.AltKey && !args.MetaKey && Visible)
        {
            Open = false;
            Dismissed = true;
            return true;
        }

        return false;
    }

    /// <summary>Whether the key is Enter or Space without a modifier: what activates a control (the tap of a keyboard).</summary>
    public static bool IsActivationKey(KeyboardEventArgs args)
        => (args.Key == "Enter" || args.Key == " ") && !args.CtrlKey && !args.AltKey && !args.MetaKey && !args.ShiftKey;

    /// <summary>Closes a tapped card now (another card was revealed): the timer is cancelled. Returns whether a card was open.</summary>
    public bool Close()
    {
        _timer?.Cancel();
        _timer?.Dispose();
        _timer = null;
        var wasOpen = Open;
        Open = false;
        return wasOpen;
    }

    /// <summary>Forgets everything (the control was enabled again): the next disabled period starts with a closed card.</summary>
    public void Clear()
    {
        Close();
        Dismissed = false;
        Focused = false;
        Hovered = false;
    }

    /// <summary>Cancels the tap timer.</summary>
    public void Dispose()
    {
        _timer?.Cancel();
        _timer?.Dispose();
        _timer = null;
    }
}
