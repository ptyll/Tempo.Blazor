using Microsoft.AspNetCore.Components.Web;

namespace Tempo.Blazor.Components.DocumentEditor;

/// <summary>
/// The show / dismiss state of the reason tooltip of a disabled editor control (decision DE-RIBBON-DISABLED-REASON-ACCESSIBLE), shared by the ribbon's reason proxies and the header's
/// reason buttons: it opens on focus, on hover and on a tap (a touch has neither), and the first Escape dismisses it without moving the focus (WCAG 1.4.13). The CSS paints the card; this
/// only decides WHEN it is visible, so Escape can be kept from reaching a host's own Escape handler exactly while the card is up.
/// </summary>
internal sealed class DocumentReasonTooltipState(Action invalidate) : IDisposable
{
    private static readonly TimeSpan TapDuration = TimeSpan.FromSeconds(4);

    private CancellationTokenSource? _timer;

    public bool Open { get; private set; }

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
        Reset();
    }

    public void OnEnter() => Hovered = true;

    public void OnLeave()
    {
        Hovered = false;
        Reset();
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

    /// <summary>Closes a tapped card now (another card was revealed): the timer is cancelled.</summary>
    public void Close()
    {
        _timer?.Cancel();
        _timer?.Dispose();
        _timer = null;
        Open = false;
    }

    // Leaving re-arms a dismissed card; a TAPPED card keeps its own ~4 s (a touch fires a synthetic mouseleave right after the tap, which must not close it).
    private void Reset()
    {
        Dismissed = false;
    }

    public void Dispose()
    {
        _timer?.Cancel();
        _timer?.Dispose();
        _timer = null;
    }
}
