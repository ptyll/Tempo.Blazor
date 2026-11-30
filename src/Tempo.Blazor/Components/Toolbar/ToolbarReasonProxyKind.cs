namespace Tempo.Blazor.Components.Toolbar;

/// <summary>What a disabled toolbar control is, so its <see cref="TmToolbarReasonProxy"/> can mirror the role of the control it covers.</summary>
public enum ToolbarReasonProxyKind
{
    /// <summary>A native select: the proxy is a combobox (<c>aria-expanded="false"</c>).</summary>
    Select,

    /// <summary>Any popup trigger - a colour picker, a dropdown, a menu button: the proxy is a button with the real trigger's <c>aria-haspopup</c> (<see cref="TmToolbarReasonProxy.PopupKind"/>).</summary>
    Picker,
}
