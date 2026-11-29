namespace Tempo.Blazor.Components.DocumentEditor;

/// <summary>
/// The ONE source of the words behind a disabled ribbon command (decision DE-RIBBON-DISABLED-REASON-ACCESSIBLE), cascaded by the ribbon to every
/// <see cref="DocumentRibbonButton"/> and to the reason of the ribbon's selects, pickers and dropdowns. It reads the live state of the ribbon when asked,
/// so a fixed cascading value never goes stale.
/// </summary>
/// <remarks>
/// The same registry reason the command palette shows (<c>DocumentEditorCommandState.DisabledReasonKey</c>), so a command that is disabled reads the same
/// everywhere. <see langword="null"/> means "the ribbon has nothing more specific": the caller falls back to the generic "unavailable" text.
/// </remarks>
internal sealed class DocumentRibbonDisabledReasons(Func<string?, string?> resolve)
{
    /// <summary>The reason command <paramref name="command"/> is disabled, or <see langword="null"/> when the ribbon knows no specific one.</summary>
    public string? For(string? command) => resolve(command);
}
