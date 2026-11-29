namespace Tempo.Blazor.Components.DocumentEditor;

// Redesign 146c7e1b, phase 25: the memory of "Fit text column" (the phone's zoom pill). The engine reports that command's result as a plain "custom" zoom, so
// the editor remembers the percent it ended at and keeps the pill's entry checked only while the zoom still equals it. The command is armed with the percent
// the page had and settles on the FIRST report or answer afterwards: a changed percent is the result; an UNCHANGED percent in a report is the stale one of the
// same render (the pending flag stays until the answer); the command's own ANSWER is the last word - it overrides any report since the arm, an unchanged percent
// in it is the result too (the page was already at the text column), and an answer that is no custom zoom (a refused or replaced command) disarms the memory.
internal sealed class DocumentTextColumnMemory
{
    private bool _armed;
    private bool _pending;
    private int _fromPercent;

    /// <summary>The percent "Fit text column" ended at, or null when the memory is empty or the command has not settled yet.</summary>
    internal int? Percent { get; private set; }

    /// <summary>Whether the command ran and its result has not been reported yet.</summary>
    internal bool Pending => _pending;

    /// <summary>Arms the memory just before the command runs; <paramref name="currentPercent"/> is the zoom the page has now.</summary>
    internal void Arm(int currentPercent)
    {
        Forget();
        _armed = true;
        _pending = true;
        _fromPercent = currentPercent;
    }

    /// <summary>Ends the memory (any other zoom command, a refused command).</summary>
    internal void Forget()
    {
        _armed = false;
        _pending = false;
        Percent = null;
    }

    /// <summary>A view-state report, or the command's own answer (<paramref name="isAnswer"/>). See the type comment for what each settles.</summary>
    internal void Report(int percent, bool isCustomPreset, bool isAnswer)
    {
        var usable = percent > 0 && isCustomPreset;
        if (isAnswer)
        {
            if (!_armed)
            {
                return;
            }

            if (!usable)
            {
                Forget();
                return;
            }

            _pending = false;
            Percent = percent;
            return;
        }

        if (!usable)
        {
            return;
        }

        if (_pending)
        {
            if (percent != _fromPercent)
            {
                _pending = false;
                Percent = percent;
            }

            return;
        }

        // Settled: a later report with another percent (a pinch, a button) ends the memory instead of leaving a stale percent behind.
        if (Percent is { } remembered && remembered != percent)
        {
            Percent = null;
        }
    }

    /// <summary>Whether the zoom is still the one "Fit text column" ended at.</summary>
    internal bool IsAt(int percent) => Percent is { } remembered && remembered == percent;
}
