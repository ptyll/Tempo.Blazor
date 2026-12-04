namespace Tempo.Blazor.Components.DocumentEditor;

/// <summary>What a disabled ribbon control is, so its reason proxy can mirror its role.</summary>
public enum DocumentRibbonProxyKind
{
    /// <summary>A native select: the proxy is a combobox (<c>aria-expanded="false"</c>).</summary>
    Select,

    /// <summary>A colour picker or a dropdown: the proxy is a button with the real trigger's <c>aria-haspopup</c>.</summary>
    Picker,
}
