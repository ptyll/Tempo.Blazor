using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Tempo.Blazor.Components.DocumentEditor;

/// <summary>
/// Binds <c>menu-keys.mjs</c> to one root element: the one thing a Blazor-owned roving group (a menu, a radio group) cannot do for itself is cancel the BROWSER default of its
/// navigation keys (<c>@onkeydown:preventDefault</c> is decided at render time for every key of the element, so it would swallow Tab and Escape too). Without the module the
/// arrows still move the focus; they may also scroll the page behind the group. The ONE binding of the zoom pill's menu and of the alignment radio groups.
/// </summary>
internal sealed class DocumentMenuKeysBinding(IJSRuntime js) : IAsyncDisposable
{
    private const string ModulePath = "./_content/Tempo.Blazor.DocumentEditor/js/document-editor/interop/menu-keys.mjs";

    private IJSObjectReference? _module;
    private ElementReference? _root;
    private Task _attach = Task.CompletedTask;
    private bool _disposed;

    /// <summary>Attaches the key guard to <paramref name="root"/> (best effort; a second call re-attaches). A no-op once the binding is disposed.</summary>
    public Task AttachAsync(ElementReference root)
        => _disposed ? Task.CompletedTask : _attach = AttachCoreAsync(root);

    // DisposeAsync awaits the attach in flight, so an attach that was still loading the module or still talking to it is finished (and then detached and released by
    // DisposeAsync) instead of leaving a listener or a module behind.
    private async Task AttachCoreAsync(ElementReference root)
    {
        try
        {
            _module ??= await js.InvokeAsync<IJSObjectReference>("import", ModulePath);
            if (_disposed)
            {
                // The component went away while the module was loading: nothing attaches, and the module is released here (DisposeAsync saw none).
                await ReleaseModuleAsync();
                return;
            }

            if (_module is not null)
            {
                await _module.InvokeVoidAsync("attachMenuKeys", root);
                _root = root;
            }
        }
        catch (Exception ex) when (IsInteropGone(ex))
        {
            // Best effort: without the module the arrows still move the focus, they may also scroll the page behind.
        }
    }

    /// <summary>Detaches the key guard from the root it was attached to (the module stays loaded for the next attach).</summary>
    public async Task DetachAsync()
    {
        if (_module is null || _root is not { } root)
        {
            return;
        }

        _root = null;
        try
        {
            await _module.InvokeVoidAsync("detachMenuKeys", root);
        }
        catch (Exception ex) when (IsInteropGone(ex))
        {
            // The runtime is already gone, and the listener with it.
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        await _attach;
        await DetachAsync();
        await ReleaseModuleAsync();
    }

    private async Task ReleaseModuleAsync()
    {
        var module = _module;
        _module = null;
        if (module is null)
        {
            return;
        }

        try
        {
            await module.DisposeAsync();
        }
        catch (Exception ex) when (IsInteropGone(ex))
        {
            // The runtime is already gone.
        }
    }

    private static bool IsInteropGone(Exception ex)
        => ex is JSException or InvalidOperationException or JSDisconnectedException or TaskCanceledException or ObjectDisposedException;
}
