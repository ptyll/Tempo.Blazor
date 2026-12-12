using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Tempo.Blazor.Localization;
using Tempo.Blazor.Components.Filters;
using Tempo.Blazor.Components.Overlay;
using Tempo.Blazor.Interfaces;
using Tempo.Blazor.Models;

namespace Tempo.Blazor.Components.DataTable;

/// <summary>
/// Manages saved views for data tables, allowing users to save, load, and apply
/// column configurations, filters, and grouping settings.
/// </summary>
public partial class TmViewManager : ComponentBase
{
    /// <summary>When true, show the active view name beside the view toggle icon.</summary>
    [Parameter] public bool ShowActiveViewName { get; set; }

    /// <summary>
    /// When true, the Views toggle uses the small outline button so it lines up with the other
    /// card-toolbar triggers (Choose columns, Export). Default false keeps the plain toggle.
    /// </summary>
    [Parameter] public bool Compact { get; set; }

    /// <summary>
    /// How the Views panel presents on a narrow viewport. Default <see cref="PanelPresentation.Popover"/> keeps the anchored panel;
    /// <see cref="PanelPresentation.Auto"/> turns it into a full-width bottom sheet on a mobile viewport. 
    /// <c>TmDataTable</c> and <c>TmMultiViewList</c> pass Auto together with their own mobile opt-in.
    /// </summary>
    [Parameter] public PanelPresentation MobilePresentation { get; set; } = PanelPresentation.Popover;

    /// <summary>
    /// When true, each non-default view offers Set as default. The choice is persisted through
    /// <see cref="Provider"/> and the list reloads; <see cref="OnSetDefault"/> is notified afterwards.
    /// A failed write is reported in the panel error and does not change the current default.
    /// </summary>
    [Parameter] public bool AllowSetDefault { get; set; }

    /// <summary>Raised when the user requests that a view become the default.</summary>
    [Parameter] public EventCallback<DataTableView> OnSetDefault { get; set; }

    /// <summary>Data provider for views.</summary>
    [Parameter, EditorRequired] public IDataTableViewProvider Provider { get; set; } = default!;

    /// <summary>
    /// Unique identifier for this table instance. 
    /// Used to scope saved views to specific tables (e.g., "employees", "projects").
    /// </summary>
    [Parameter, EditorRequired] public string ViewContext { get; set; } = default!;

    /// <summary>Callback when a view is applied.</summary>
    [Parameter] public EventCallback<DataTableView> OnViewApplied { get; set; }

    /// <summary>Callback to get current view state.</summary>
    [Parameter] public Func<DataTableView>? GetCurrentView { get; set; }

    /// <summary>Callback to get current active filters.</summary>
    [Parameter] public Func<List<ActiveFilter>>? GetCurrentFilters { get; set; }

    /// <summary>Callback when creating a new view.</summary>
    [Parameter] public EventCallback<DataTableView> OnCreateView { get; set; }

    /// <summary>Available columns for selection.</summary>
    [Parameter] public List<ViewColumnInfo> AvailableColumns { get; set; } = [];

    /// <summary>Filter definitions for the filter builder.</summary>
    [Parameter] public List<FilterDefinition> FilterDefinitions { get; set; } = [];

    /// <summary>Available columns for grouping selection in the view modal.</summary>
    [Parameter] public List<ViewColumnInfo> AvailableGroupableColumns { get; set; } = [];

    /// <summary>
    /// Universal display resolver for field labels and filter values.
    /// Passed from parent TmDataTable/TmMultiViewList — flows to FilterBuilder.
    /// </summary>
    [Parameter] public Func<string, string?, string?>? DisplayResolver { get; set; }

    /// <summary>Whether the user can create tenant-wide views.</summary>
    [Parameter] public bool CanCreateTenantViews { get; set; } = true;

    /// <summary>Current user's identifier for personal views.</summary>
    [Parameter] public string? CurrentUserId { get; set; }

    /// <summary>Current tenant identifier.</summary>
    [Parameter] public string? CurrentTenantId { get; set; }

    private bool _isOpen;
    private ElementReference _toggleRef;
    private string? _statusMessage;
    private string? _pendingFocusId;

    [Inject] private IJSRuntime JSRuntime { get; set; } = default!;

    private IJSObjectReference? _overlayModule;

    private void SetOpen(bool open)
    {
        _isOpen = open;
        // A stale announcement must not replay when the panel is reopened.
        _statusMessage = null;
    }

    // Per instance. A hardcoded id restores focus to the first manager on the page.
    private readonly string _instanceId = Guid.NewGuid().ToString("N")[..8];
    private string _toggleId => $"view-manager-toggle-{_instanceId}";
    private string _nameId => $"view-name-{_instanceId}";
    private bool _showModal;
    private List<DataTableView> _views = [];
    private DataTableView? _editingView;
    private bool _saveCurrent;
    private DataTableView? _defaultView;
    private DataTableView? _activeView;

    // Modal form fields
    private string _viewName = "";
    private ViewScope _viewScope = ViewScope.Personal;
    private List<string> _selectedColumns = [];
    private List<string> _selectedGroupColumns = [];
    private List<ActiveFilter> _viewFilters = [];
    private string? _errorMessage;

    private bool _dataLoaded;

    /// <summary>Initializes the view manager and loads saved views.</summary>
    protected override async Task OnInitializedAsync()
    {
        if (_dataLoaded) return;
        await LoadViewsAsync();
        _dataLoaded = true;
    }

    private async Task<bool> LoadViewsAsync()
    {
        try
        {
            _views = (await Provider.GetViewsAsync(ViewContext, CurrentTenantId, CurrentUserId)).ToList();
            _defaultView = await Provider.GetDefaultViewAsync(ViewContext, CurrentTenantId, CurrentUserId);
            return true;
        }
        catch
        {
            _views = [];
            return false;
        }
    }

    private async Task ToggleDropdownAsync()
    {
        _isOpen = !_isOpen;
        if (_isOpen)
        {
            // Refresh views when opening dropdown
            await LoadViewsAsync();
            StateHasChanged();
        }
    }

    private void CloseDropdown()
    {
        _isOpen = false;
    }

    private string? ToggleTitle => ShowActiveViewName && _activeView is not null ? _activeView.Name : null;

    private string SetDefaultLabel(DataTableView view) => string.Format(
        System.Globalization.CultureInfo.CurrentCulture, Loc["TmViewManager_SetDefaultNamed"], view.Name);

    private async Task RequestSetDefaultAsync(DataTableView view)
    {
        if (string.IsNullOrEmpty(view.Id))
            return;

        DataTableView persisted;
        try
        {
            _errorMessage = null;
            await Provider.SetDefaultViewAsync(ViewContext, view.Id, CurrentTenantId, CurrentUserId);
            if (!await LoadViewsAsync())
            {
                // LoadViewsAsync swallows provider faults, so a failed reload would otherwise empty
                // the panel silently and OnSetDefault would still fire with a stale view.
                _errorMessage = Loc["TmViewManager_SetDefaultFailed"];
                return;
            }
            persisted = _views.FirstOrDefault(v => v.Id == view.Id) ?? view;
        }
        catch (Exception ex)
        {
            // Only a failed write is a set-default failure here (a failed reload is handled above).
            // A consumer callback that throws after the default was saved must not be reported as a
            // failed save, nor swallowed.
            _errorMessage = OperationError(ex, Loc["TmViewManager_SetDefaultFailed"]);
            return;
        }

        // The reloaded list makes the picked view the default, so its Set-as-default button leaves
        // the DOM: announce the change and move focus back into the panel (WCAG 2.4.3 / 4.1.3).
        _statusMessage = string.Format(
            System.Globalization.CultureInfo.CurrentCulture, Loc["TmViewManager_SetDefaultDone"], persisted.Name);
        _pendingFocusId = persisted.Id;

        if (OnSetDefault.HasDelegate)
            await OnSetDefault.InvokeAsync(persisted);
    }

    /// <summary>Applies the focus a completed Set-as-default requested after Blazor applied the render.</summary>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_pendingFocusId is null)
            return;

        var viewId = _pendingFocusId;
        _pendingFocusId = null;
        await FocusViewByIdAsync(viewId);
    }

    private async Task FocusViewByIdAsync(string viewId)
    {
        try
        {
            _overlayModule ??= await JSRuntime.InvokeAsync<IJSObjectReference>(
                "import", "./_content/Tempo.Blazor/js/overlay.js");
            if (_overlayModule is null)
                return;
            await _overlayModule.InvokeVoidAsync(
                "focusById", $"{_toggleId}-view-{viewId}", new { preventScroll = true });
        }
        catch (JSDisconnectedException)
        {
            // The circuit/browser is gone; nothing to focus.
        }
        catch (TaskCanceledException)
        {
            // The render was superseded; the next render re-arms if needed.
        }
        catch (JSException)
        {
            // The panel or module may be mid-teardown; never let focus handling throw.
        }
    }

    /// <summary>Releases the lazy overlay.js module import.</summary>
    public async ValueTask DisposeAsync()
    {
        try
        {
            if (_overlayModule is not null)
                await _overlayModule.DisposeAsync();
        }
        catch (Exception circuitClosing) when (circuitClosing is JSDisconnectedException or OperationCanceledException)
        {
            // The circuit is already gone.
        }
    }

    private async Task ApplyViewAsync(DataTableView view)
    {
        _activeView = view;
        CloseDropdown();
        try
        {
            await OnViewApplied.InvokeAsync(view);
        }
        catch
        {
            // Silently ignore apply failures
        }
    }

    private async Task DeleteViewAsync(DataTableView view)
    {
        if (!CanDeleteView(view)) return;

        try
        {
            _errorMessage = null;
            if (view.Id != null)
            {
                await Provider.DeleteViewAsync(ViewContext, view.Id);
            }
            await LoadViewsAsync();
        }
        catch (Exception ex)
        {
            _errorMessage = OperationError(ex, Loc["TmViewManager_DeleteError"]);
        }
    }

    private void OpenCreateModal()
    {
        _editingView = null;
        _saveCurrent = false;
        _viewName = "";
        _viewScope = ViewScope.Personal;
        _selectedColumns = AvailableColumns.Where(c => c.Visible).Select(c => c.Key).ToList();
        _selectedGroupColumns = [];
        // Use current filters if available
        _viewFilters = GetCurrentFilters?.Invoke() ?? [];
        _showModal = true;
        _isOpen = false;
    }

    private void OpenEditModal(DataTableView view)
    {
        _editingView = view;
        _saveCurrent = false;
        _viewName = view.Name;
        _viewScope = view.Scope;
        _selectedColumns = view.VisibleColumns?.ToList() ?? [];
        _selectedGroupColumns = view.GroupByColumns?.ToList() ?? [];
        _viewFilters = view.Filters?.Select(ResolveActiveFilter).ToList() ?? [];
        _showModal = true;
        _isOpen = false;
    }

    private void CloseModal()
    {
        _showModal = false;
        _editingView = null;
    }

    private void ToggleColumn(string columnKey, bool isChecked)
    {
        if (isChecked)
        {
            if (!_selectedColumns.Contains(columnKey))
                _selectedColumns.Add(columnKey);
        }
        else
        {
            _selectedColumns.Remove(columnKey);
        }
    }

    private void ToggleGroupColumn(string columnKey, bool isChecked)
    {
        if (isChecked)
        {
            if (!_selectedGroupColumns.Contains(columnKey))
                _selectedGroupColumns.Add(columnKey);
        }
        else
        {
            _selectedGroupColumns.Remove(columnKey);
        }
    }

    private async Task SaveViewAsync()
    {
        if (string.IsNullOrWhiteSpace(_viewName)) return;
        if (!_selectedColumns.Any()) return;

        try
        {
            _errorMessage = null;
            await SaveViewCoreAsync();
        }
        catch (Exception ex)
        {
            _errorMessage = OperationError(ex, Loc["TmViewManager_SaveError"]);
        }
    }

    private async Task SaveViewCoreAsync()
    {
        var view = new DataTableView
        {
            Id = _editingView?.Id ?? Guid.NewGuid().ToString(),
            Name = _viewName.Trim(),
            Scope = _viewScope,
            TenantId = _viewScope == ViewScope.Tenant ? CurrentTenantId : null,
            VisibleColumns = _selectedColumns.ToList(),
            Filters = _viewFilters.Select(f => new FilterConfig
            {
                FieldName = f.FieldName,
                Operator = f.Operator.ToString(),
                Value = f.Value?.ToString() ?? ""
            }).ToList(),
            GroupByColumns = _selectedGroupColumns.ToList(),
            SortColumn = _editingView?.SortColumn,
            SortDirection = _editingView?.SortDirection ?? "asc",
            PageSize = _editingView?.PageSize ?? 10,
            IsDefault = _editingView?.IsDefault ?? false,
            CreatedBy = CurrentUserId ?? "system",
            CreatedAt = _editingView?.CreatedAt ?? DateTime.UtcNow,
            ModifiedAt = DateTime.UtcNow
        };

        await Provider.SaveViewAsync(ViewContext, view, CurrentTenantId, CurrentUserId);
        
        // If editing current active view, re-apply it to refresh data with new filters
        if (_editingView != null && _activeView?.Id == _editingView.Id)
        {
            _activeView = view;
            await OnViewApplied.InvokeAsync(view);
        }
        else if (_editingView == null)
        {
            // New view created - set as active and notify parent
            _activeView = view;
            await OnCreateView.InvokeAsync(view);
            await OnViewApplied.InvokeAsync(view);
        }

        await LoadViewsAsync();
        StateHasChanged();
        CloseModal();
    }

    private async Task CreateViewFromCurrentAsync()
    {
        if (GetCurrentView == null) return;

        var current = GetCurrentView();
        _editingView = null;
        _saveCurrent = true;
        _viewName = $"{current.Name} {Loc["TmViewManager_CopySuffix"]}";
        _viewScope = ViewScope.Personal;
        _selectedColumns = current.VisibleColumns?.ToList() ?? AvailableColumns.Where(c => c.Visible).Select(c => c.Key).ToList();
        _selectedGroupColumns = current.GroupByColumns?.ToList() ?? [];
        _viewFilters = current.Filters?.Select(ResolveActiveFilter).ToList() ?? [];
        _showModal = true;
        _isOpen = false;
    }

    private string GetScopeLabel(ViewScope scope) => scope switch
    {
        ViewScope.Tenant => "Tenant",
        _ => "Personal"
    };

    private bool CanEditView(DataTableView view) => view.Scope switch
    {
        ViewScope.Personal => view.CreatedBy == CurrentUserId,
        ViewScope.Tenant => CanCreateTenantViews,
        _ => false
    };

    private bool CanDeleteView(DataTableView view) => CanEditView(view) && !view.IsDefault;

    private static string OperationError(Exception ex, string fallback)
        => ex is DataTableViewOperationException typed
           && !string.IsNullOrWhiteSpace(typed.UserMessage)
            ? typed.UserMessage
            : fallback;

    private static FilterOperator ParseOperator(string? op) => Helpers.FilterOperatorParser.Parse(op);

    private ActiveFilter ResolveActiveFilter(FilterConfig f)
    {
        var fieldLabel = DisplayResolver?.Invoke(f.FieldName, null)
            ?? FilterDefinitions.FirstOrDefault(d => d.FieldName == f.FieldName)?.FieldLabel
            ?? f.FieldName;
        var displayValue = DisplayResolver?.Invoke(f.FieldName, f.Value) ?? f.Value;
        return new ActiveFilter(f.FieldName, fieldLabel, ParseOperator(f.Operator), f.Value, displayValue);
    }
}

/// <summary>Information about an available column.</summary>
public class ViewColumnInfo
{
    /// <summary>Unique identifier for the column.</summary>
    public string Key { get; set; } = "";
    /// <summary>Display title of the column.</summary>
    public string Title { get; set; } = "";
    /// <summary>Whether the column is visible by default.</summary>
    public bool Visible { get; set; } = true;
}
