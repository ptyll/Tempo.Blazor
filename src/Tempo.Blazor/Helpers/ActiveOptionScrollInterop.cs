using Microsoft.JSInterop;

namespace Tempo.Blazor.Helpers;

/// <summary>
/// Per-instance wrapper around the <c>tm-active-option</c> ES module: scrolls the option a listbox names through
/// <c>aria-activedescendant</c> into the view of its scroller (<c>block: nearest</c>). Lazily imported on first use; every interop failure
/// (bUnit, prerender, disconnected circuit) is swallowed, so a missing module only means the row is not scrolled. Public so the sibling
/// packages (the NotionEditor menus) reuse the one implementation instead of copying the module.
/// </summary>
public sealed class ActiveOptionScrollInterop : IAsyncDisposable
{
    private const string ModulePath = "./_content/Tempo.Blazor/js/tm-active-option.js";

    private readonly LazyJsModule _lazy;

    /// <summary>Creates the wrapper over <paramref name="js"/>; nothing is imported until the first <see cref="ScrollAsync"/>.</summary>
    public ActiveOptionScrollInterop(IJSRuntime js) => _lazy = new LazyJsModule(js, ModulePath);

    /// <summary>Scrolls the element with <paramref name="optionId"/> into view.</summary>
    public async Task ScrollAsync(string optionId)
        => await _lazy.TryInvokeVoidAsync("scrollOptionIntoView", optionId, null);

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _lazy.DisposeAsync();
}
