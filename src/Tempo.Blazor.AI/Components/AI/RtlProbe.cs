using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Tempo.Blazor.Components.AI;

/// <summary>
/// The .NET half of core <c>tm-rtl.js</c> for AI surfaces that must mirror arrow
/// semantics. One lazily imported module; every call is guarded so prerender,
/// bUnit and a disconnected circuit keep 2.18 LTR meaning instead of throwing.
/// </summary>
/// <remarks>
/// Direction is probed once per surface after first paint. The module path is the
/// public static asset (<c>_content/Tempo.Blazor/js/tm-rtl.js</c>); the AI package
/// does not reach into core internals.
/// </remarks>
internal sealed class RtlProbe : IAsyncDisposable
{
    private const string ModulePath = "./_content/Tempo.Blazor/js/tm-rtl.js";

    private readonly IJSRuntime _js;
    private IJSObjectReference? _module;
    private bool _disposed;

    /// <summary>Creates the probe over the runtime the component was rendered with.</summary>
    /// <param name="js">The runtime to import the module from.</param>
    public RtlProbe(IJSRuntime js) => _js = js;

    /// <summary>
    /// True when the element's computed direction is rtl. False wherever JavaScript
    /// is unavailable, the import fails, or the element is not yet in the tree.
    /// </summary>
    /// <param name="element">The rendered root the surface keys its direction off.</param>
    public async Task<bool> IsRtlAsync(ElementReference element)
    {
        if (_disposed || element.Id is null)
        {
            return false;
        }

        try
        {
            _module ??= await _js.InvokeAsync<IJSObjectReference>("import", ModulePath);
            if (_module is null)
            {
                return false;
            }

            var direction = await _module.InvokeAsync<string>("directionOf", element);
            return string.Equals(direction, "rtl", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception exception) when (IsInteropFailure(exception))
        {
            _module = null;
            return false;
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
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
        catch (Exception exception) when (IsInteropFailure(exception))
        {
            // A disposed runtime owns the module; releasing it again would throw.
        }
    }

    private static bool IsInteropFailure(Exception exception)
        => exception is JSException or JSDisconnectedException or OperationCanceledException
            or InvalidOperationException or NotSupportedException or ObjectDisposedException
            or ArgumentException;
}
