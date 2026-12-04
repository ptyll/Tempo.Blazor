using Tempo.Blazor.Components.Inputs;
using Tempo.Blazor.Models;
using Microsoft.JSInterop;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Tempo.Blazor.Components.Spreadsheet.Enums;
using Tempo.Blazor.Components.Spreadsheet.Models;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Components.Feedback;

namespace Tempo.Blazor.Components.Spreadsheet;

public partial class TmSpreadsheetFormatCellsDialog
{
    static TmSpreadsheetFormatCellsDialog() => SpreadsheetIcons.EnsureRegistered();


    // Per-instance id suffix: the ids below are implementation detail, never a selector contract.
    private readonly string _idSuffix = Guid.NewGuid().ToString("N")[..8];

    private string CategoryLabelDomId => $"spreadsheet-fcd-category-label-{_idSuffix}";

    /// <summary>The DOM id of a form control, so its visible <c>&lt;label for&gt;</c> names it (the axe <c>label</c> rule); unique per dialog instance.</summary>
    private string FieldId(string name) => $"spreadsheet-fcd-{name}-{_idSuffix}";

    [Parameter, EditorRequired] public SpreadsheetCellStyle Style { get; set; } = new();
    [Parameter, EditorRequired] public EventCallback<SpreadsheetCellStyle> OnApply { get; set; }
    [Parameter, EditorRequired] public EventCallback OnClose { get; set; }

    /// <summary>
    /// The id of the element focus returns to on close — the host spreadsheet passes its grid root so
    /// focus lands on the grid. Null falls back to the element focused before the dialog opened.
    /// </summary>
    [Parameter] public string? RestoreFocusTargetId { get; set; }

    /// <summary>
    /// The layout the dialog renders. <see cref="TmLayoutMode.Auto"/> follows the viewport scope (a
    /// fullscreen panel on the narrow one); a forced value pins the mode without measuring, so a test
    /// can render that presentation without a DOM.
    /// </summary>
    [Parameter] public TmLayoutMode LayoutMode { get; set; } = TmLayoutMode.Auto;

    /// <summary>The viewport's layout, when the app provides a viewport-scope observer.</summary>
    [CascadingParameter(Name = TmLayoutScopes.Viewport)] private TmLayoutContext? Viewport { get; set; }

    /// <summary>
    /// Whether the dialog presents the category as a select above the options (the phone layout). A
    /// forced <see cref="LayoutMode"/> wins; <see cref="TmLayoutMode.Auto"/> reads the viewport scope.
    /// </summary>
    private bool Mobile => LayoutMode switch
    {
        TmLayoutMode.Mobile => true,
        TmLayoutMode.Auto => Viewport?.IsMobile == true,
        _ => false
    };

    /// <summary>The category choices as core select options (labels localized per language).</summary>
    private IReadOnlyList<SelectOption<string>> CategoryOptions =>
        _numberCategories.Select(c => new SelectOption<string>(c, Loc[$"TmSpreadsheet_NumCat_{c}"])).ToList();

    private void OnCategorySelected(string? category)
    {
        if (string.IsNullOrEmpty(category) || string.Equals(category, _selectedCategory, StringComparison.Ordinal))
        {
            return;
        }

        _selectedCategory = category;
        // The phone reaches the category through this select (the desktop/tablet listbox calls
        // OnCategoryClick); both paths must refresh the working number format, or Apply wrote the
        // PREVIOUS category's format.
        UpdateNumberFormat();
    }

    private void OnDecimalPlacesChanged(int? value)
    {
        _numDecimalPlaces = Math.Clamp(value ?? _numDecimalPlaces, 0, 30);
        UpdateNumberFormat();
    }


    private SpreadsheetCellStyle _workingStyle = new();

    // Number tab state
    private string _selectedCategory = "General";
    private int _numDecimalPlaces = 2;
    private bool _numThousands = false;
    private string _currencySymbol = "Kč";

    // Border tab state
    private SpreadsheetBorderStyle _borderStyle = SpreadsheetBorderStyle.Thin;
    private string _borderColor = "#000000";

    private static readonly string[] _numberCategories =
    [
        "General", "Number", "Currency", "Accounting", "Date", "Percentage", "Custom", "Text"
    ];

    private static readonly string[] _dateFormats =
    [
        "d.M.yyyy", "dd.MM.yyyy", "d. MMMM yyyy", "MMMM yyyy", "yyyy-MM-dd", "d.M.yy"
    ];

    private static readonly string[] _customFormats =
    [
        "General", "0", "0.00", "#,##0", "#,##0.00", "0%", "0.00%", "0.00E+00",
        "# ?/?", "# ??/??", "d.M.yyyy", "dd.MM.yyyy", "H:mm", "H:mm:ss",
        "d.M.yyyy H:mm", "@", "\"Kč\"#,##0.00", "_-\"Kč\"* #,##0.00_-"
    ];

    private static readonly string[] _fontFamilies =
    [
        "Arial", "Calibri", "Courier New", "Georgia", "Segoe UI",
        "Times New Roman", "Verdana", "Comic Sans MS", "Impact", "Trebuchet MS"
    ];

    private static readonly string[] _colorPalette =
    [
        "#000000", "#404040", "#808080", "#bfbfbf", "#ffffff",
        "#c00000", "#ff0000", "#ffc000", "#ffff00", "#92d050",
        "#00b050", "#00b0f0", "#0070c0", "#002060", "#7030a0",
        "#ff6600", "#ff9900", "#ffcc00", "#99ff00", "#33cc33",
        "#00cccc", "#3399ff", "#0000ff", "#6600cc", "#cc00cc",
        "#ffcccc", "#ffe0cc", "#fff2cc", "#e2efda", "#dae3f3",
        "#d6e4f7", "#d9e1f2", "#e8daef", "#fce4d6", "#fce5cd",
        "#fff2cc", "#ebf3da", "#d9e8fb", "#deebf7", "#ededed"
    ];

    private string _previewText = "AaBbCcYyZz";

    protected override void OnParametersSet()
    {
        if (!VisibleTabs.Contains(_activeTab, StringComparer.Ordinal))
        {
            _activeTab = "Number";
        }

        _workingStyle = Style.Clone();
        InitNumberTabFromFormat(_workingStyle.NumberFormat);
    }

    private void InitNumberTabFromFormat(string format)
    {
        if (format is "General" or "")
        {
            _selectedCategory = "General";
        }
        else if (format.Contains("yyyy") || format.Contains("MM") || format.Contains("dd"))
        {
            _selectedCategory = "Date";
        }
        else if (format.EndsWith('%'))
        {
            _selectedCategory = "Percentage";
            _numDecimalPlaces = format.Contains('.') ? format.Length - format.IndexOf('.') - 2 : 0;
        }
        else if (format.Contains("Kč") || format.Contains('$') || format.Contains('€'))
        {
            _selectedCategory = "Currency";
        }
        else if (format == "@")
        {
            _selectedCategory = "Text";
        }
        else
        {
            _selectedCategory = "Custom";
        }
    }

    // Per-item element references: the roving tabindex needs the DOM focus on the option it just
    // moved to, so the newly selected option's reference is focused after the render that moved it.
    private readonly Dictionary<string, ElementReference> _categoryElements = [];
    private string? _pendingCategoryFocus;

    private void SelectCategory(string cat)
    {
        _selectedCategory = cat;
        UpdateNumberFormat();
        _pendingCategoryFocus = cat;
    }

    /// <summary>A click selects a category and hands it the DOM focus so the arrows work next.</summary>
    private void OnCategoryClick(string cat) => SelectCategory(cat);

    /// <summary>
    /// Listbox keyboard contract: ↑/↓ step through the categories and Home/End jump to the ends.
    /// The roving tabindex keeps exactly one tab stop, and the focus follows the selection after the
    /// render. Space/Enter have nothing to emulate (the option is a div and the selection already
    /// follows the arrows), and other keys fall through to the dialog's root shortcuts
    /// (Ctrl+Enter = Apply).
    /// </summary>
    private void OnCategoryKeyDown(KeyboardEventArgs e)
    {
        var index = Array.IndexOf(_numberCategories, _selectedCategory);
        if (index < 0)
        {
            index = 0;
        }

        switch (e.Key)
        {
            case "ArrowDown":
                SelectCategory(_numberCategories[Math.Min(index + 1, _numberCategories.Length - 1)]);
                break;
            case "ArrowUp":
                SelectCategory(_numberCategories[Math.Max(index - 1, 0)]);
                break;
            case "Home":
                SelectCategory(_numberCategories[0]);
                break;
            case "End":
                SelectCategory(_numberCategories[^1]);
                break;
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        var target = _pendingCategoryFocus;
        _pendingCategoryFocus = null;
        if (target is null || !_categoryElements.TryGetValue(target, out var element))
        {
            return;
        }

        try
        {
            await element.FocusAsync();
        }
        catch (Exception e) when (e is JSException or JSDisconnectedException or TaskCanceledException)
        {
            // The tab can be switched away between the click and the render, or the circuit can be down.
        }
    }

    private void OnCurrencySymbolChange(Microsoft.AspNetCore.Components.ChangeEventArgs e)
    {
        _currencySymbol = e.Value?.ToString() ?? "Kč";
        UpdateNumberFormat();
    }

    private void ClearBackgroundColor()
    {
        _workingStyle.BackgroundColor = "transparent";
    }

    private void UpdateNumberFormat()
    {
        _workingStyle.NumberFormat = _selectedCategory switch
        {
            "General" => "General",
            "Number" => BuildNumberFormat(_numDecimalPlaces, _numThousands, null),
            "Currency" => BuildNumberFormat(_numDecimalPlaces, true, _currencySymbol),
            "Accounting" => $"_-\"{_currencySymbol}\"* {BuildNumberFormat(_numDecimalPlaces, true, null)}_-",
            "Percentage" => _numDecimalPlaces == 0 ? "0%" : $"0.{"0".PadRight(_numDecimalPlaces, '0')}%",
            "Text" => "@",
            _ => _workingStyle.NumberFormat
        };
    }

    private static string BuildNumberFormat(int decimals, bool thousands, string? currency)
    {
        var intPart = thousands ? "#,##0" : "0";
        var decPart = decimals > 0 ? "." + new string('0', decimals) : "";
        var fmt = intPart + decPart;
        if (currency is not null)
            fmt = $"\"{currency}\" {fmt}";
        return fmt;
    }

    private void ApplyOutsideBorder()
    {
        var border = new SpreadsheetBorder(_borderStyle, _borderColor);
        _workingStyle.BorderTop = border;
        _workingStyle.BorderRight = new SpreadsheetBorder(_borderStyle, _borderColor);
        _workingStyle.BorderBottom = new SpreadsheetBorder(_borderStyle, _borderColor);
        _workingStyle.BorderLeft = new SpreadsheetBorder(_borderStyle, _borderColor);
    }

    private void ApplyAllBorders()
    {
        ApplyOutsideBorder();
    }

    private void ApplyThickBorder()
    {
        _workingStyle.BorderTop = new SpreadsheetBorder(SpreadsheetBorderStyle.Thick, _borderColor);
        _workingStyle.BorderRight = new SpreadsheetBorder(SpreadsheetBorderStyle.Thick, _borderColor);
        _workingStyle.BorderBottom = new SpreadsheetBorder(SpreadsheetBorderStyle.Thick, _borderColor);
        _workingStyle.BorderLeft = new SpreadsheetBorder(SpreadsheetBorderStyle.Thick, _borderColor);
    }

    private SpreadsheetBorder ToggleBorder(SpreadsheetBorder current)
        => current.Style == SpreadsheetBorderStyle.None
            ? new SpreadsheetBorder(_borderStyle, _borderColor)
            : new SpreadsheetBorder(SpreadsheetBorderStyle.None, current.Color);

    private void ToggleBorderTop() => _workingStyle.BorderTop = ToggleBorder(_workingStyle.BorderTop);
    private void ToggleBorderBottom() => _workingStyle.BorderBottom = ToggleBorder(_workingStyle.BorderBottom);
    private void ToggleBorderLeft() => _workingStyle.BorderLeft = ToggleBorder(_workingStyle.BorderLeft);
    private void ToggleBorderRight() => _workingStyle.BorderRight = ToggleBorder(_workingStyle.BorderRight);

    private string GetPreviewStyle()
    {
        var sb = new System.Text.StringBuilder();
        sb.Append($"font-family: {_workingStyle.FontFamily}; font-size: {_workingStyle.FontSize}pt;");
        if (_workingStyle.Bold) sb.Append(" font-weight: bold;");
        if (_workingStyle.Italic) sb.Append(" font-style: italic;");
        var decorations = new System.Text.StringBuilder();
        if (_workingStyle.DoubleUnderline) decorations.Append(" underline");
        else if (_workingStyle.Underline) decorations.Append(" underline");
        if (_workingStyle.StrikeThrough) decorations.Append(" line-through");
        if (decorations.Length > 0)
        {
            sb.Append($" text-decoration:{decorations};");
            if (_workingStyle.DoubleUnderline) sb.Append(" text-decoration-style: double;");
        }
        if (_workingStyle.ForeColor is not null and not "#000000")
            sb.Append($" color: {_workingStyle.ForeColor};");
        if (_workingStyle.BackgroundColor is not null and not "transparent")
            sb.Append($" background-color: {_workingStyle.BackgroundColor};");
        sb.Append($" text-align: {PreviewAlignment()};");
        return sb.ToString();
    }

    /// <summary>
    /// The preview aligns like the cell will: an explicit horizontal alignment wins, otherwise a
    /// numeric format (Number/Currency/Accounting/Percentage) right-aligns and the rest stays left.
    /// </summary>
    private string PreviewAlignment() => _workingStyle.HorizontalAlign switch
    {
        SpreadsheetHorizontalAlign.Right => "right",
        SpreadsheetHorizontalAlign.Center => "center",
        SpreadsheetHorizontalAlign.Left => "left",
        _ => IsNumericCategory(_selectedCategory) ? "right" : "left"
    };

    private static bool IsNumericCategory(string category) => category is
        "Number" or "Currency" or "Accounting" or "Percentage";

    private void Apply()
    {
        OnApply.InvokeAsync(_workingStyle);
    }

    /// <summary>
    /// The dialog's Ctrl+Enter -> Apply shortcut. Escape is the modal's own: the shared frame owns the
    /// document-level listener and the focus trap, so the package never re-handles it.
    /// </summary>
    private void OnKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Enter" && e.CtrlKey)
        {
            Apply();
        }
    }
}
