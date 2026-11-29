using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Tempo.Blazor.Components.DocumentEditor;

/// <summary>
/// The shared state machine of an alignment radio group (decision DE-ALIGNMENT-RADIOGROUP): the radios' element references, the key guard of <see cref="DocumentMenuKeysBinding"/>,
/// the arrow-key choice and the focus that follows it. The panels keep their markup and their own value; this owns the parts that were identical.
/// </summary>
/// <remarks>
/// <see cref="IsKeyboardEdit"/> is true exactly while an arrow-key choice is being reported to the host (set before the change callback, cleared in a <c>finally</c>), so the editor can
/// leave the focus on the radio instead of returning it to the document - an internal signal read through the panel's <c>@ref</c>, not a parameter and not a callback (no extra
/// host render). The focus move itself waits until the new value has rendered AND the target radio is the checked one.
/// </remarks>
internal sealed class DocumentRadioGroupController : IAsyncDisposable
{
    private readonly DocumentMenuKeysBinding _keys;
    private int? _pendingFocus;

    public DocumentRadioGroupController(IJSRuntime js, int count)
    {
        _keys = new DocumentMenuKeysBinding(js);
        Radios = new ElementReference[count];
    }

    /// <summary>The element references of the radios, captured with <c>@ref="Controller.Radios[index]"</c>.</summary>
    public ElementReference[] Radios { get; }

    /// <summary>The group element (the key guard is attached to it).</summary>
    public ElementReference Group { get; set; }

    /// <summary>Whether an arrow-key choice is being reported to the host right now.</summary>
    public bool IsKeyboardEdit { get; private set; }

    /// <summary>A click (or any other way of choosing) supersedes a focus move the arrows still had pending.</summary>
    public void CancelPendingFocus() => _pendingFocus = null;

    /// <summary>Handles the key of the radio at <paramref name="index"/>: an arrow / Home / End chooses the radio it lands on through <paramref name="choose"/>.</summary>
    public async Task HandleKeyDownAsync(KeyboardEventArgs args, int index, Func<int, Task> choose)
    {
        if (DocumentRadioGroupKeys.Target(args, index, Radios.Length) is not { } target || target == index)
        {
            return;
        }

        _pendingFocus = null;
        IsKeyboardEdit = true;
        try
        {
            await choose(target);
        }
        finally
        {
            IsKeyboardEdit = false;
        }

        // Only now: the choice was reported. The focus moves once the target is the CHECKED radio of a render (a host that did not take the value never gets the focus moved).
        _pendingFocus = target;
    }

    /// <summary>Call from <c>OnAfterRenderAsync</c>: attaches the key guard once and moves the focus to the chosen radio when it is the checked one.</summary>
    /// <param name="firstRender">Whether this is the first render.</param>
    /// <param name="checkedIndex">The index of the radio that is checked in this render.</param>
    public async Task AfterRenderAsync(bool firstRender, int checkedIndex)
    {
        if (firstRender)
        {
            await _keys.AttachAsync(Group);
        }

        if (_pendingFocus is { } index && index == checkedIndex)
        {
            _pendingFocus = null;
            try
            {
                await Radios[index].FocusAsync();
            }
            catch (Exception ex) when (ex is JSException or InvalidOperationException or TaskCanceledException)
            {
                // The panel went away (or the circuit did) between the key and the focus move.
            }
        }
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _keys.DisposeAsync();
}
