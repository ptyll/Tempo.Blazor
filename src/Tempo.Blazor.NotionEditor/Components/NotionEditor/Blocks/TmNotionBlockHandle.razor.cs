using Microsoft.AspNetCore.Components;
using Tempo.Blazor.NotionEditor.Enums;
using Tempo.Blazor.NotionEditor.Interfaces;

namespace Tempo.Blazor.Components.NotionEditor.Blocks;

/// <summary>
/// Start-side block handle: add-below, drag grip, and options menu. On a narrow page the
/// three collapse to one grip (the menu, which is also the drag handle and whose first
/// item is Add block). Positioned absolutely before the parent block.
/// </summary>
public partial class TmNotionBlockHandle : ComponentBase
{
    // ── Parameters ───────────────────────────────────────────────────────────

    [Parameter, EditorRequired]
    public IPageBlock Block { get; set; } = default!;

    [Parameter] public EventCallback          OnAddClicked         { get; set; }
    [Parameter] public EventCallback          OnDelete             { get; set; }
    [Parameter] public EventCallback          OnDuplicate          { get; set; }
    [Parameter] public EventCallback<BlockType> OnTurnInto         { get; set; }
    [Parameter] public EventCallback          OnMoveTo             { get; set; }
    [Parameter] public EventCallback          OnCopyLink           { get; set; }
    [Parameter] public EventCallback          OnComment            { get; set; }
    [Parameter] public EventCallback          OnNewThread          { get; set; }
    [Parameter] public EventCallback<CalloutVariant> OnCalloutVariantChange { get; set; }
    [Parameter] public EventCallback<string?> OnTextColorChange    { get; set; }
    [Parameter] public EventCallback<string?> OnBackgroundChange   { get; set; }

    // ── State ────────────────────────────────────────────────────────────────

    private bool _showMenu;
    private ElementReference _menuButtonRef;

    // ── Handlers ─────────────────────────────────────────────────────────────

    private async Task HandleAddClickedAsync() => await OnAddClicked.InvokeAsync();

    private void ToggleMenu() => _showMenu = !_showMenu;

    private async Task CloseMenuAsync()
    {
        if (!_showMenu)
            return;

        _showMenu = false;
        await InvokeAsync(StateHasChanged);

        try
        {
            await _menuButtonRef.FocusAsync();
        }
        catch
        {
        }
    }
}
