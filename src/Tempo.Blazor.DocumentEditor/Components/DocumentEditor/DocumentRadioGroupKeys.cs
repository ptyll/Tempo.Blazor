using Microsoft.AspNetCore.Components.Web;

namespace Tempo.Blazor.Components.DocumentEditor;

/// <summary>
/// The keyboard model of a WAI-ARIA radio group, for the editor's single-choice segment rows (the table alignment, the cell vertical alignment): ONE roving tab stop on the
/// checked radio, and an arrow both MOVES the focus and CHECKS the radio it lands on (a radio group has no separate "activate" step), wrapping at the ends. Home / End jump to
/// the first / last. Tab, Enter and Space are never handled here (Tab leaves the group; Enter and Space reach the native click of the button).
/// </summary>
internal static class DocumentRadioGroupKeys
{
    /// <summary>The index of the radio the key moves to, or <c>null</c> when the key is not a radio navigation key (or carries a modifier that means something else).</summary>
    /// <param name="args">The key event of the focused radio.</param>
    /// <param name="index">The index of the focused radio.</param>
    /// <param name="count">How many radios the group has.</param>
    public static int? Target(KeyboardEventArgs args, int index, int count)
        => args.CtrlKey || args.AltKey || args.MetaKey ? null : Target(args.Key, index, count);

    /// <summary>The index of the radio the key moves to, or <c>null</c> when it is not a radio navigation key.</summary>
    public static int? Target(string key, int index, int count)
    {
        if (count <= 0)
        {
            return null;
        }

        return key switch
        {
            "ArrowRight" or "ArrowDown" => (index + 1) % count,
            "ArrowLeft" or "ArrowUp" => (index - 1 + count) % count,
            "Home" => 0,
            "End" => count - 1,
            _ => null,
        };
    }
}
