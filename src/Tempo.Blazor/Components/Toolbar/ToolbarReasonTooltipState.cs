using Microsoft.AspNetCore.Components.Web;

namespace Tempo.Blazor.Components.Toolbar;

/// <summary>
/// The show / dismiss state of the reason tooltip of a disabled toolbar control (<see cref="TmToolbarButton.DisabledReason"/>, <see cref="TmToolbarReasonProxy"/>), shared by both so the
/// two cannot drift: the card opens on keyboard focus, on hover and on a tap (a touch has neither), and the first Escape dismisses it without moving the focus (WCAG 1.4.13). The CSS
/// paints the card; this only decides WHEN it is visible, so Escape can be reported exactly while the card is up.
/// </summary>
internal sealed class ToolbarReasonTooltipState(Action invalidate) : IDisposable
{
    /// <summary>How long a tapped reason stays open (a touch has no hover or focus to hold it).</summary>
    internal static readonly TimeSpan TapDuration = TimeSpan.FromSeconds(4);

    private CancellationTokenSource? _timer;

    /// <summary>A tap (or Enter / Space) opened the card and its timer has not run out.</summary>
    public bool Open { get; private set; }

    /// <summary>Escape dismissed the card; the next focus / hover (after a blur / leave) brings it back.</summary>
    public bool Dismissed { get; private set; }

    public bool Focused { get; private set; }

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
            await Task.Delay(TapDuration, token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        Open = false;
        invalidate();
    }

    public void OnFocus() => Focused = true;

    public void OnBlur()
    {
        Focused = false;
        Dismissed = false;
    }

    public void OnEnter() => Hovered = true;

    // Leaving re-arms a dismissed card; a TAPPED card keeps its own ~4 s (a touch fires a synthetic mouseleave right after the tap, which must not close it).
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

    public void Dispose()
    {
        _timer?.Cancel();
        _timer?.Dispose();
        _timer = null;
    }
}
