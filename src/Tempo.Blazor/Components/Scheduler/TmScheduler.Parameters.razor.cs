using Microsoft.AspNetCore.Components;
using Tempo.Blazor.Abstractions.Layout;
using Tempo.Blazor.Abstractions.WorkItems;
using Tempo.Blazor.Interfaces;
using Tempo.Blazor.Models;

namespace Tempo.Blazor.Components.Scheduler;

// The public parameter surface of TmScheduler. It lives in its own partial so the markup
// file stays under the 1200-line source ceiling (N270/F13); the class is one type either way.
public partial class TmScheduler
{
    /// <summary>Client-side event list. Alternative to DataProvider.</summary>
    [Parameter] public IReadOnlyList<TmScheduleEvent>? Events { get; set; }

    /// <summary>Server-side calendar-event provider. Takes priority over Events if both are set.</summary>
    [Parameter] public IScheduleDataProvider? DataProvider { get; set; }

    /// <summary>
    /// Unified work-item source shared with other components (Gantt, Notion). When set (and no
    /// <see cref="DataProvider"/> is given), scheduled work items overlapping the visible range are
    /// loaded and shown as calendar events, and drag/resize changes are persisted back through it
    /// (when the provider declares the Update capability).
    /// </summary>
    [Parameter] public ITmWorkItemProvider? WorkItemSource { get; set; }

    /// <summary>Active view type.</summary>
    [Parameter] public TmScheduleViewType View { get; set; } = TmScheduleViewType.Month;

    /// <summary>
    /// How the Timeline view lays out its columns: the hour slots of one day (the default, the shape
    /// every host had) or the days of the range with one row per resource — the channel × day board.
    /// The day scale loads, titles and steps the week the Week view renders.
    /// </summary>
    [Parameter] public TmSchedulerTimelineScale TimelineScale { get; set; } = TmSchedulerTimelineScale.Hours;

    /// <summary>Fires when the view type changes.</summary>
    [Parameter] public EventCallback<TmScheduleViewType> ViewChanged { get; set; }

    /// <summary>Currently displayed date (determines visible range). Defaults to today in the display zone.</summary>
    [Parameter] public DateTime CurrentDate { get; set; }

    /// <summary>Fires when navigation changes the date.</summary>
    [Parameter] public EventCallback<DateTime> CurrentDateChanged { get; set; }

    /// <summary>Currently selected date.</summary>
    [Parameter] public DateTime? SelectedDate { get; set; }

    /// <summary>Fires when a date is selected.</summary>
    [Parameter] public EventCallback<DateTime?> SelectedDateChanged { get; set; }

    /// <summary>Fires when an event is clicked.</summary>
    [Parameter] public EventCallback<TmScheduleEvent> OnEventClick { get; set; }

    /// <summary>
    /// The selected event, matched by <see cref="TmScheduleEvent.Id"/>. The matching event gets
    /// <c>aria-current="true"</c> and a <c>--selected</c> class. A day or slot click selects the day
    /// and does not clear this.
    /// </summary>
    [Parameter] public TmScheduleEvent? SelectedEvent { get; set; }

    /// <summary>Fires when the user selects an event.</summary>
    [Parameter] public EventCallback<TmScheduleEvent?> SelectedEventChanged { get; set; }

    /// <summary>
    /// Host content for the right-hand panel. Rendered through the core <c>TmSidePanel</c>
    /// (<c>Presentation = Auto</c>): docked on the right on desktop, a side sheet on tablet, a bottom
    /// sheet on mobile. Null renders nothing, so the default markup is unchanged.
    /// </summary>
    [Parameter] public RenderFragment? SidePanel { get; set; }

    /// <summary>
    /// Detail of the selected event, rendered in the same <c>TmSidePanel</c> as <see cref="SidePanel"/>.
    /// An event click opens it; Escape (or the panel close) closes it and returns focus to that event.
    /// The host supplies the body — the scheduler never invents attendees, RSVP or categories.
    /// </summary>
    [Parameter] public RenderFragment<TmScheduleEvent>? EventDetailTemplate { get; set; }

    /// <summary>
    /// Accessible title of the docked panel header when no event detail is showing. Null uses the
    /// localized default (<c>TmSidePanel_DefaultTitle</c>, "Side panel"), so the header is never just
    /// the close button. An open detail replaces it with <c>TmScheduler_EventDetail</c>.
    /// </summary>
    [Parameter] public string? SidePanelTitle { get; set; }

    /// <summary>
    /// Whether the side panel is open. Two-way with <see cref="SidePanelOpenChanged"/>. An event click
    /// opens it when <see cref="EventDetailTemplate"/> is set; closing it clears that detail.
    /// </summary>
    [Parameter] public bool SidePanelOpen { get; set; }

    /// <summary>Fires when the side panel opens or closes.</summary>
    [Parameter] public EventCallback<bool> SidePanelOpenChanged { get; set; }

    /// <summary>
    /// Resource ids the views keep. An empty list (the default) keeps every resource and every event.
    /// A non-empty list keeps Timeline rows, TimeGrid resource columns, and Month and Agenda events
    /// whose <see cref="TmScheduleEvent.ResourceId"/> is in the list. A list whose ids match no known
    /// resource is not a filter either: it keeps every event, so a stale selection hides nothing.
    /// </summary>
    [Parameter] public IReadOnlyList<string> SelectedResourceIds { get; set; } = [];

    /// <summary>Fires when the built-in resource filter changes the selection.</summary>
    [Parameter] public EventCallback<IReadOnlyList<string>> SelectedResourceIdsChanged { get; set; }

    /// <summary>
    /// When true, and <see cref="Resources"/> has entries, the toolbar offers the core resource filter
    /// ("Resources ▾", <c>data-tm-group="filter"</c>). On mobile the popup is the F3 bottom sheet.
    /// Default false, so an existing toolbar is unchanged.
    /// </summary>
    [Parameter] public bool ShowResourceFilter { get; set; }

    /// <summary>Fires when an empty time slot is clicked.</summary>
    [Parameter] public EventCallback<(DateTime Start, DateTime End)> OnSlotClick { get; set; }

    /// <summary>Fires after an event is moved or resized via drag and drop.</summary>
    [Parameter] public EventCallback<TmScheduleEvent> OnEventChanged { get; set; }

    /// <summary>Fires when right-clicking on an empty time slot.</summary>
    [Parameter] public EventCallback<SchedulerSlotContext> OnSlotContextMenu { get; set; }

    /// <summary>Fires when right-clicking on an event.</summary>
    [Parameter] public EventCallback<SchedulerEventContext> OnEventContextMenu { get; set; }

    /// <summary>Resources for grouping (timeline/resource views).</summary>
    [Parameter] public IReadOnlyList<TmScheduleResource>? Resources { get; set; }

    /// <summary>
    /// First day of the week (0 = Sunday, 1 = Monday, …, 6 = Saturday). Default: 1 (Monday).
    /// Drives the month grid, the week range and the week title together; values outside 0–6 wrap.
    /// </summary>
    [Parameter] public int FirstDayOfWeek { get; set; } = 1;

    /// <summary>Work day start time.</summary>
    [Parameter] public TimeOnly WorkDayStart { get; set; } = new(8, 0);

    /// <summary>Work day end time.</summary>
    [Parameter] public TimeOnly WorkDayEnd { get; set; } = new(17, 0);

    /// <summary>Slot duration in minutes for day/week views.</summary>
    [Parameter] public int SlotDuration { get; set; } = 30;

    /// <summary>Whether events are read-only (no drag/resize).</summary>
    [Parameter] public bool ReadOnly { get; set; }

    /// <summary>When true, hides the hourly time grid body in Day and Week views (only column headers and all-day row are shown).</summary>
    [Parameter] public bool HideTimeGrid { get; set; }

    /// <summary>When true, events are rendered in adjacent-month day cells visible in the month grid. Default: true.</summary>
    [Parameter] public bool ShowAdjacentMonthEvents { get; set; } = true;

    /// <summary>
    /// When true, Saturday and Sunday cells (month) and columns (day/week) get
    /// <c>tm-scheduler-month-day--weekend</c> / <c>tm-scheduler-timegrid-col--weekend</c>.
    /// Default false, so an existing host keeps the previous unmarked grid.
    /// </summary>
    [Parameter] public bool HighlightWeekends { get; set; }

    /// <summary>
    /// Paint of an all-day event. <see cref="TmAllDayEventStyle.Solid"/> (the default) keeps the
    /// historical solid fill. <see cref="TmAllDayEventStyle.Tinted"/> uses the shared tinted surface
    /// and adds <c>tm-scheduler-event--tinted</c>.
    /// </summary>
    [Parameter] public TmAllDayEventStyle AllDayEventStyle { get; set; } = TmAllDayEventStyle.Solid;

    /// <summary>
    /// Custom event template. Replaces the inner content of an event in every view (month, day, week,
    /// agenda, timeline); the positioning wrapper and resize handles stay. In Agenda the row is a
    /// native <c>&lt;button&gt;</c>, so the template must be phrasing content only — no nested
    /// buttons or other interactive elements.
    /// </summary>
    [Parameter] public RenderFragment<TmScheduleEvent>? EventTemplate { get; set; }

    /// <summary>Number of days the Agenda view loads, renders and navigates by. Default: 30.</summary>
    [Parameter] public int AgendaDays { get; set; } = 30;

    /// <summary>Maximum events shown in a month day cell before "+N more". Default: 3.</summary>
    [Parameter] public int MaxVisibleEvents { get; set; } = 3;

    /// <summary>
    /// Maximum events shown in a month day cell on a mobile layout. Default: 1, so a phone cell keeps
    /// one chip and the "+N more" link. Desktop and tablet keep <see cref="MaxVisibleEvents"/>.
    /// </summary>
    [Parameter] public int CompactMaxVisibleEvents { get; set; } = 1;

    /// <summary>
    /// Pins the scheduler's layout. <see cref="TmLayoutMode.Auto"/> measures the scheduler's own
    /// container; a forced value renders that layout without a DOM measurement, which is what a test uses.
    /// </summary>
    [Parameter] public TmLayoutMode LayoutMode { get; set; } = TmLayoutMode.Auto;

    /// <summary>
    /// The mobile action bar. <see cref="TmSchedulerMobileActionBar.None"/> (default) renders nothing,
    /// so an existing host is unchanged. <see cref="TmSchedulerMobileActionBar.Auto"/> renders the bar
    /// on a mobile layout only.
    /// </summary>
    [Parameter] public TmSchedulerMobileActionBar MobileActionBar { get; set; } = TmSchedulerMobileActionBar.None;

    /// <summary>
    /// Fires when the "+N more" button of a month day cell is activated, with that day's date.
    /// Without a delegate the scheduler opens that day in the Day view, but only when the host binds
    /// both <c>@bind-View</c> and <c>@bind-CurrentDate</c>; with either binding missing the click is inert.
    /// </summary>
    [Parameter] public EventCallback<DateTime> OnMoreClick { get; set; }

    /// <summary>Additional CSS class(es).</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>Whether the toolbar shows a Print button (uses the browser print dialog with print CSS). Default: true.</summary>
    [Parameter] public bool AllowPrint { get; set; } = true;

    /// <summary>Views offered in the toolbar switcher. Null offers every view.</summary>
    [Parameter] public IReadOnlyList<TmScheduleViewType>? Views { get; set; }

    /// <summary>Host content rendered before the navigation group.</summary>
    [Parameter] public RenderFragment? HeaderStart { get; set; }

    /// <summary>Host content rendered after the view switcher, before the overflow menu.</summary>
    [Parameter] public RenderFragment? HeaderActions { get; set; }

    /// <summary>When false, the toolbar row — which is this component's header — is not rendered. Default true.</summary>
    [Parameter] public bool ShowHeader { get; set; } = true;

    /// <summary>Fires when the user clicks the add button. The button renders only when a delegate is bound.</summary>
    [Parameter] public EventCallback OnAddClick { get; set; }

    /// <summary>Which days the week view renders. <see cref="TmSchedulerWeekDays.WorkWeek"/> hides the weekend.</summary>
    [Parameter] public TmSchedulerWeekDays WeekDays { get; set; } = TmSchedulerWeekDays.FullWeek;

    /// <summary>How many weeks the month grid renders. <see cref="TmSchedulerMonthWeeks.Auto"/> drops an empty trailing week.</summary>
    [Parameter] public TmSchedulerMonthWeeks MonthWeeks { get; set; } = TmSchedulerMonthWeeks.Six;

    /// <summary>When false, Day, Week and Timeline render only the working hours. Default true, the full day.</summary>
    [Parameter] public bool ShowFullDay { get; set; } = true;

    /// <summary>When true, slots outside the working day are tinted. Default false, so a full day stays unmarked.</summary>
    [Parameter] public bool HighlightOffHours { get; set; }

    /// <summary>When set, Day, Week and Timeline scroll this time into view after the first render. Null does not scroll.</summary>
    [Parameter] public TimeSpan? ScrollToTime { get; set; }

    /// <summary>
    /// When true, Day, Week and Timeline re-apply <see cref="ScrollToTime"/> once after the first
    /// completed <c>LoadEventsAsync</c> for each (view, visible-range) key — unless the user scrolled
    /// the grid while that load was pending, in which case the user's scroll wins, the re-apply is
    /// skipped and the key is treated as handled. Returning to a seen key (Week → Day → Week) does
    /// not scroll again. Changing <see cref="ScrollToTime"/> or <see cref="DataProvider"/> clears the
    /// seen-key set so the next completed load can re-apply. Default false keeps the 2.16
    /// once-per-grid contract. An explicit <see cref="ScrollToTimeAsync"/> always applies.
    /// </summary>
    [Parameter] public bool RescrollOnEventsLoaded { get; set; }

    /// <summary>
    /// When true (the default), the default resource header in Day, Week and Timeline paints an
    /// initials avatar. With the default <c>true</c> the DOM is byte-identical to 2.16. Ignored when
    /// <see cref="ResourceHeaderTemplate"/> is set.
    /// </summary>
    [Parameter] public bool ShowResourceAvatars { get; set; } = true;

    /// <summary>When true, today's column draws the current-time indicator. Default true.</summary>
    [Parameter] public bool ShowNowIndicator { get; set; } = true;

    /// <summary>Replaces the default resource header in the time grid and the timeline.</summary>
    [Parameter] public RenderFragment<TmScheduleResource>? ResourceHeaderTemplate { get; set; }

    /// <summary>When true, a timed event names its resource under the title.</summary>
    [Parameter] public bool ShowEventResource { get; set; }

    /// <summary>
    /// When true, a touch hint renders under the toolbar. It is visible only on a coarse pointer
    /// with no hover (<c>(hover: none) and (pointer: coarse)</c>). Default false: a host opts in.
    /// </summary>
    [Parameter] public bool ShowTouchHint { get; set; }

    /// <summary>
    /// Display timezone (IANA id such as <c>Europe/Prague</c>, or a Windows id). When set, event times
    /// are converted to this zone at the render boundary (DST-aware). When null, the machine-local
    /// timezone is used and non-recurring events are passed through unchanged for backward compatibility.
    /// </summary>
    [Parameter] public string? TimeZoneId { get; set; }
}
