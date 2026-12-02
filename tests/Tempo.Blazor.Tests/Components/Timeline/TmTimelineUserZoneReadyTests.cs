using Bunit;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Tempo.Blazor.Components.Timeline;
using Tempo.Blazor.Interfaces;
using Tempo.Blazor.Localization;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.Timeline;

/// <summary>
/// The timeline root reports whether the user's time zone has been read (<c>data-tz-resolved</c>),
/// so a host or an E2E spec waits for that explicit signal instead of polling the stamps.
/// </summary>
public class TmTimelineUserZoneReadyTests : LocalizationTestBase
{
    private sealed record Entry(
        string Id, string EntryType, string AuthorName, string? AuthorAvatarUrl, DateTimeOffset CreatedAt,
        string? HtmlContent, string? PlainContent, bool IsInternal,
        IReadOnlyDictionary<string, string>? Metadata = null) : ITimelineEntry;

    private static Entry[] Entries() =>
        [new("e1", "comment", "Alice", null, DateTimeOffset.UtcNow.AddHours(-5), null, "Text", false)];

    /// <summary>
    /// The zone "arrives" while the first render reads it: the first <see cref="IsResolved"/> read answers
    /// false and raises <see cref="Changed"/> — i.e. before any after-render of the component ran.
    /// </summary>
    private sealed class ZoneArrivingDuringFirstRender : ITmUserTimeZone
    {
        private bool _arrived;

        public TimeZoneInfo Zone => TimeZoneInfo.Utc;

        public bool IsResolved
        {
            get
            {
                if (_arrived)
                {
                    return true;
                }

                _arrived = true;
                Changed?.Invoke(this, EventArgs.Empty);
                return false;
            }
        }

        public event EventHandler? Changed;

        public void SetZone(TimeZoneInfo zone) => throw new NotSupportedException();
    }

    [Fact]
    public void Changed_raised_before_any_after_render_still_flips_the_attribute()
    {
        Services.AddSingleton<ITmUserTimeZone>(new ZoneArrivingDuringFirstRender());

        var cut = Render<TmTimeline>(p => p.Add(c => c.Entries, Entries()));

        cut.WaitForAssertion(() =>
            cut.Find(".tm-timeline").GetAttribute("data-tz-resolved").Should().Be("true"));
    }

    [Fact]
    public async Task Root_is_not_resolved_until_the_zone_arrives_then_flips_on_the_Changed_event()
    {
        var zone = new StubTmUserTimeZone(TimeZoneInfo.Utc, resolved: false);
        Services.AddSingleton<ITmUserTimeZone>(zone);

        var cut = Render<TmTimeline>(p => p.Add(c => c.Entries, Entries()));
        cut.Find(".tm-timeline").GetAttribute("data-tz-resolved").Should().Be("false");

        await cut.InvokeAsync(() => zone.SetZone(TimeZoneInfo.Utc));

        cut.WaitForAssertion(() =>
            cut.Find(".tm-timeline").GetAttribute("data-tz-resolved").Should().Be("true"));
    }

    [Fact]
    public void Root_is_resolved_straight_away_when_the_zone_is_already_known()
    {
        Services.AddSingleton<ITmUserTimeZone>(new StubTmUserTimeZone(TimeZoneInfo.Utc));

        var cut = Render<TmTimeline>(p => p.Add(c => c.Entries, Entries()));

        cut.Find(".tm-timeline").GetAttribute("data-tz-resolved").Should().Be("true");
    }

    [Fact]
    public void Root_carries_no_attribute_when_no_user_zone_is_registered()
    {
        var cut = Render<TmTimeline>(p => p.Add(c => c.Entries, Entries()));

        cut.Find(".tm-timeline").HasAttribute("data-tz-resolved").Should().BeFalse();
    }
}
