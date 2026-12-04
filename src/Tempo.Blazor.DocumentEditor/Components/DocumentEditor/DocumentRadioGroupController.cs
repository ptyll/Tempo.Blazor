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
    private string? _attachedGroupId;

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

    /// <summary>Whether a focus move (the arrow key's choice) still waits for its radio to be the checked, rendered one.</summary>
    public bool HasPendingFocus => _pendingFocus is not null;

    /// <summary>A click (or any other way of choosing) supersedes a focus move the arrows still had pending.</summary>
    public void CancelPendingFocus() => _pendingFocus = null;

    /// <summary>Handles the key of the radio at <paramref name="index"/>: an arrow / Home / End chooses the radio it lands on through <paramref name="choose"/>.</summary>
    /// <param name="args">The key event of the focused radio.</param>
    /// <param name="index">The position of the focused radio among the radios that are rendered.</param>
    /// <param name="choose">Reports the chosen position to the host.</param>
    /// <param name="count">
    /// How many radios the group renders right now, when that is fewer than the controller was created for (a group whose short set hides some tiles). The arrows
    /// wrap at THIS count. Defaults to every radio.
    /// </param>
    public async Task HandleKeyDownAsync(KeyboardEventArgs args, int index, Func<int, Task> choose, int? count = null)
    {
        if (DocumentRadioGroupKeys.Target(args, index, Math.Min(count ?? Radios.Length, Radios.Length)) is not { } target || target == index)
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

    /// <summary>
    /// Call from <c>OnAfterRenderAsync</c>: attaches the key guard to the group element once it EXISTS and moves the focus to the chosen radio when it is the checked one.
    /// </summary>
    /// <param name="firstRender">Whether this is the first render (kept for the callers; the attach no longer depends on it).</param>
    /// <param name="checkedIndex">The index of the radio that is checked in this render.</param>
    /// <remarks>
    /// A conditionally rendered group (an inspector section that appears when its callback is bound) has a default <see cref="ElementReference"/> (<c>Id == null</c>) at the
    /// first render: attaching then would hand the module an undefined root. The attach waits for the first render in which the group element exists, and runs again for a
    /// group element that was re-created (a new <c>Id</c>).
    /// </remarks>
    public async Task AfterRenderAsync(bool firstRender, int checkedIndex)
    {
        _ = firstRender;
        var groupId = Group.Id;
        if (groupId is null)
        {
            // The group is not (or no longer) in the DOM: nothing to attach to, and a later element is a new one.
            _attachedGroupId = null;
        }
        else if (!string.Equals(groupId, _attachedGroupId, StringComparison.Ordinal))
        {
            _attachedGroupId = groupId;
            await _keys.AttachAsync(Group);
        }

        // A radio that is not rendered (or an index outside the group) cannot take the focus: the move stays pending for the render that has it.
        if (_pendingFocus is { } index && index == checkedIndex && index >= 0 && index < Radios.Length && Radios[index].Id is not null)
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
