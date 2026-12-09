using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using NSubstitute;
using Tempo.Blazor.Components.DataTable;
using Tempo.Blazor.Interfaces;
using Tempo.Blazor.Models;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.DataTable;

/// <summary>Public so NSubstitute can proxy <c>IDataTableDataProvider&lt;PagedPerson&gt;</c>.</summary>
public record PagedPerson(string Name, int Index);

/// <summary>
/// Controlled server paging (TN25): the <c>Page</c>/<c>PageChanged</c> pair, the public
/// <c>GoToPageAsync</c> and the reload that keeps the current page, plus the clamp that follows a
/// result set shrinking underneath the table.
/// </summary>
public class TmDataTablePageApiTests : LocalizationTestBase
{
    private const int Total = 95; // 10 pages of 10 → page 10 holds 5 rows

    private static List<PagedPerson> Rows(int page, int size, int total)
        => Enumerable.Range((page - 1) * size + 1, Math.Max(0, Math.Min(size, total - (page - 1) * size)))
            .Select(i => new PagedPerson($"Row {i}", i)).ToList();

    /// <summary>Provider over a mutable total that echoes the REQUESTED page (like an honest SQL OFFSET query).</summary>
    private sealed class FakeServer
    {
        public int Total { get; set; } = TmDataTablePageApiTests.Total;
        public List<DataTableQuery> Queries { get; } = [];
        public IDataTableDataProvider<PagedPerson> Provider { get; }

        public FakeServer()
        {
            Provider = Substitute.For<IDataTableDataProvider<PagedPerson>>();
            Provider.GetDataAsync(Arg.Any<DataTableQuery>(), Arg.Any<CancellationToken>())
                .Returns(ci =>
                {
                    var q = ci.Arg<DataTableQuery>();
                    Queries.Add(q);
                    return Task.FromResult(new PagedResult<PagedPerson>
                    {
                        Items = Rows(q.Page, q.PageSize, Total),
                        TotalCount = Total,
                        Page = q.Page,
                        PageSize = q.PageSize,
                    });
                });
        }
    }

    private IRenderedComponent<TmDataTable<PagedPerson>> RenderProvider(
        IDataTableDataProvider<PagedPerson> provider,
        Action<ComponentParameterCollectionBuilder<TmDataTable<PagedPerson>>>? extra = null)
        => Render<TmDataTable<PagedPerson>>(p =>
        {
            p.Add(c => c.DataProvider, provider);
            p.Add(c => c.DefaultPageSize, 10);
            p.AddChildContent<TmDataTableColumn<PagedPerson>>(cp => cp
                .Add(c => c.Title, "Name")
                .Add(c => c.PropertyName, "Name")
                .Add(c => c.Field, (Func<PagedPerson, object?>)(x => x.Name)));
            extra?.Invoke(p);
        });

    private static IReadOnlyList<string> Names(IRenderedComponent<TmDataTable<PagedPerson>> cut)
        => cut.FindAll("tbody tr").Select(r => r.QuerySelector("td")!.TextContent.Trim()).ToList();

    private static EventCallback<int> Capture(object receiver, List<int> into)
        => EventCallback.Factory.Create<int>(receiver, v => into.Add(v));

    // ── Page parameter ────────────────────────────────────────────

    [Fact]
    public async Task Page_SuppliedAtMount_ReachesTheProvidersVeryFirstQuery()
    {
        var server = new FakeServer();
        var cut = RenderProvider(server.Provider, p => p.Add(c => c.Page, 3));
        await cut.InvokeAsync(() => { });

        server.Queries.Should().ContainSingle().Which.Page.Should().Be(3);
        Names(cut)[0].Should().Be("Row 21");
    }

    [Fact]
    public async Task Page_ChangedByTheHost_RequeriesTheProviderOnThatPage()
    {
        var server = new FakeServer();
        var cut = RenderProvider(server.Provider, p => p.Add(c => c.Page, 1));
        await cut.InvokeAsync(() => { });
        server.Queries.Clear();

        cut.Render(p => p.Add(c => c.Page, 4));
        await cut.InvokeAsync(() => { });

        server.Queries.Should().ContainSingle().Which.Page.Should().Be(4);
        Names(cut)[0].Should().Be("Row 31");
    }

    [Fact]
    public async Task Page_SetToTheSameValueAgain_DoesNotRequery()
    {
        var server = new FakeServer();
        var cut = RenderProvider(server.Provider, p => p.Add(c => c.Page, 2));
        await cut.InvokeAsync(() => { });
        server.Queries.Clear();

        cut.Render(p => p.Add(c => c.Page, 2));
        await cut.InvokeAsync(() => { });

        server.Queries.Should().BeEmpty();
    }

    [Fact]
    public async Task Page_BelowOne_Throws()
    {
        var server = new FakeServer();
        var act = () => { RenderProvider(server.Provider, p => p.Add(c => c.Page, 0)); return Task.CompletedTask; };

        await act.Should().ThrowAsync<ArgumentOutOfRangeException>();
    }

    [Fact]
    public async Task Page_Null_LeavesThePagerInCharge()
    {
        // Non-breaking guard: a table that never uses Page behaves as before.
        var server = new FakeServer();
        var cut = RenderProvider(server.Provider);
        await cut.InvokeAsync(() => { });
        cut.Find("[data-testid='pagination-page-3']").Click();
        await cut.InvokeAsync(() => { });

        Names(cut)[0].Should().Be("Row 21");
        cut.Render(p => p.Add(c => c.DefaultPageSize, 10));
        Names(cut)[0].Should().Be("Row 21");
    }

    // ── PageChanged ───────────────────────────────────────────────

    [Fact]
    public async Task PageChanged_FiresWhenTheUserUsesThePager()
    {
        var changed = new List<int>();
        var server = new FakeServer();
        var cut = RenderProvider(server.Provider, p => p
            .Add(c => c.Page, 1)
            .Add(c => c.PageChanged, Capture(this, changed)));
        await cut.InvokeAsync(() => { });

        cut.Find("[data-testid='pagination-page-3']").Click();
        await cut.InvokeAsync(() => { });

        changed.Should().Equal(3);
    }

    [Fact]
    public async Task PageChanged_IsNotEchoedBackForAHostDrivenChange()
    {
        var changed = new List<int>();
        var server = new FakeServer();
        var cut = RenderProvider(server.Provider, p => p
            .Add(c => c.Page, 1)
            .Add(c => c.PageChanged, Capture(this, changed)));
        await cut.InvokeAsync(() => { });

        cut.Render(p => p.Add(c => c.Page, 5));
        await cut.InvokeAsync(() => { });

        changed.Should().BeEmpty("the host already knows the page it just set");
        server.Queries.Should().HaveCount(2);
    }

    [Fact]
    public async Task BoundPage_ChangedFromThePager_QueriesTheProviderOnlyOnce()
    {
        var server = new FakeServer();
        var page = 1;
        IRenderedComponent<TmDataTable<PagedPerson>>? cut = null;
        cut = RenderProvider(server.Provider, p => p
            .Add(c => c.Page, page)
            .Add(c => c.PageChanged, EventCallback.Factory.Create<int>(this, v =>
            {
                page = v;
                cut!.Render(q => q.Add(c => c.Page, page));
            })));
        await cut.InvokeAsync(() => { });
        server.Queries.Clear();

        cut.Find("[data-testid='pagination-page-3']").Click();
        await cut.InvokeAsync(() => { });

        server.Queries.Should().ContainSingle().Which.Page.Should().Be(3);
        page.Should().Be(3);
    }

    [Fact]
    public async Task PageChanged_FiresWithOneWhenThePageSizeChanges()
    {
        var changed = new List<int>();
        var server = new FakeServer();
        var cut = RenderProvider(server.Provider, p => p
            .Add(c => c.Page, 4)
            .Add(c => c.PageChanged, Capture(this, changed)));
        await cut.InvokeAsync(() => { });

        await cut.InvokeAsync(() => cut.Instance.ChangePageSizeAsync(25));
        await cut.InvokeAsync(() => { });

        changed.Should().Equal(1);
        server.Queries.Last().Should().Match<DataTableQuery>(q => q.Page == 1 && q.PageSize == 25);
    }

    // ── GoToPageAsync ─────────────────────────────────────────────

    [Fact]
    public async Task GoToPageAsync_NavigatesAMountedTable_AndReportsThePage()
    {
        var changed = new List<int>();
        var server = new FakeServer();
        var cut = RenderProvider(server.Provider, p => p.Add(c => c.PageChanged, Capture(this, changed)));
        await cut.InvokeAsync(() => { });

        await cut.InvokeAsync(() => cut.Instance.GoToPageAsync(6));
        await cut.InvokeAsync(() => { });

        Names(cut)[0].Should().Be("Row 51");
        changed.Should().Equal(6);
    }

    [Fact]
    public async Task GoToPageAsync_RejectsAPageBelowOne()
    {
        var server = new FakeServer();
        var cut = RenderProvider(server.Provider);
        await cut.InvokeAsync(() => { });

        var act = () => cut.InvokeAsync(() => cut.Instance.GoToPageAsync(0));

        await act.Should().ThrowAsync<ArgumentOutOfRangeException>();
    }

    // ── ReloadAsync ───────────────────────────────────────────────

    [Fact]
    public async Task ReloadAsync_RequeriesTheCurrentPage_NotPageOne()
    {
        var server = new FakeServer();
        var cut = RenderProvider(server.Provider);
        await cut.InvokeAsync(() => { });
        cut.Find("[data-testid='pagination-page-3']").Click();
        await cut.InvokeAsync(() => { });
        server.Queries.Clear();

        await cut.InvokeAsync(() => cut.Instance.ReloadAsync());

        server.Queries.Should().ContainSingle().Which.Page.Should().Be(3);
        Names(cut)[0].Should().Be("Row 21");
    }

    [Fact]
    public async Task ReloadAsync_KeepsSortAndPageSize()
    {
        var server = new FakeServer();
        var cut = RenderProvider(server.Provider, p => p.Add(c => c.DefaultSortColumn, "Name"));
        await cut.InvokeAsync(() => { });
        await cut.InvokeAsync(() => cut.Instance.GoToPageAsync(2));
        server.Queries.Clear();

        await cut.InvokeAsync(() => cut.Instance.ReloadAsync());

        server.Queries.Should().ContainSingle().Which.Should()
            .Match<DataTableQuery>(q => q.Page == 2 && q.PageSize == 10 && q.SortColumn == "Name");
    }

    [Fact]
    public async Task ReloadAsync_ClientSide_ReappliesTheCurrentItems()
    {
        var items = Enumerable.Range(1, 30).Select(i => new PagedPerson($"Row {i}", i)).ToList();
        var cut = Render<TmDataTable<PagedPerson>>(p =>
        {
            p.Add(c => c.Items, items);
            p.Add(c => c.DefaultPageSize, 10);
            p.AddChildContent<TmDataTableColumn<PagedPerson>>(cp => cp
                .Add(c => c.Title, "Name").Add(c => c.PropertyName, "Name")
                .Add(c => c.Field, (Func<PagedPerson, object?>)(x => x.Name)));
        });
        cut.Find("[data-testid='pagination-page-2']").Click();

        items.RemoveAt(10); // mutate in place — the same reference, so no parameter change
        await cut.InvokeAsync(() => cut.Instance.ReloadAsync());

        Names(cut)[0].Should().Be("Row 12");
        cut.Find("[aria-current='page']").GetAttribute("data-testid").Should().Be("pagination-page-2");
    }

    // ── Clamp after the result set shrank ────────────────────────

    [Fact]
    public async Task OutOfRangePage_AfterTheDataShrank_ClampsToTheLastPageAndReportsIt()
    {
        var changed = new List<int>();
        var server = new FakeServer();
        var cut = RenderProvider(server.Provider, p => p.Add(c => c.PageChanged, Capture(this, changed)));
        await cut.InvokeAsync(() => { });
        await cut.InvokeAsync(() => cut.Instance.GoToPageAsync(10)); // the 5-row last page
        changed.Clear();
        server.Queries.Clear();

        server.Total = 85; // the host deleted the last page's rows → page 10 no longer exists
        await cut.InvokeAsync(() => cut.Instance.ReloadAsync());
        await cut.InvokeAsync(() => { });

        server.Queries.Select(q => q.Page).Should().Equal(10, 9);
        Names(cut)[0].Should().Be("Row 81");
        cut.Find("[aria-current='page']").GetAttribute("data-testid").Should().Be("pagination-page-9");
        changed.Should().Equal(9);
    }

    [Fact]
    public async Task EmptyResult_OnALaterPage_FallsBackToPageOneWithoutLooping()
    {
        var changed = new List<int>();
        var server = new FakeServer();
        var cut = RenderProvider(server.Provider, p => p.Add(c => c.PageChanged, Capture(this, changed)));
        await cut.InvokeAsync(() => { });
        await cut.InvokeAsync(() => cut.Instance.GoToPageAsync(4));
        changed.Clear();
        server.Queries.Clear();

        server.Total = 0;
        await cut.InvokeAsync(() => cut.Instance.ReloadAsync());
        await cut.InvokeAsync(() => { });

        server.Queries.Count.Should().BeLessThanOrEqualTo(2, "one clamp retry at most — never a loop");
        Names(cut).Should().BeEmpty();
        changed.Should().Equal(1);
    }

    [Fact]
    public async Task LastPage_WithAPartialPage_IsReachableAndRenderedAsCurrent()
    {
        var server = new FakeServer();
        var cut = RenderProvider(server.Provider, p => p.Add(c => c.Page, 10));
        await cut.InvokeAsync(() => { });

        Names(cut).Should().HaveCount(5);
        cut.Find("[aria-current='page']").GetAttribute("data-testid").Should().Be("pagination-page-10");
        server.Queries.Should().ContainSingle();
    }

    [Fact]
    public async Task ControlledPageBeyondTheEnd_AtMount_ClampsAndReports()
    {
        var changed = new List<int>();
        var server = new FakeServer();
        var cut = RenderProvider(server.Provider, p => p
            .Add(c => c.Page, 40)
            .Add(c => c.PageChanged, Capture(this, changed)));
        await cut.InvokeAsync(() => { });
        await cut.InvokeAsync(() => { });

        server.Queries.Select(q => q.Page).Should().Equal(40, 10);
        changed.Should().Equal(10);
    }

    // ── Late responses ────────────────────────────────────────────

    [Fact]
    public async Task LateResponseOfAnOlderPage_IsIgnored()
    {
        var gates = new Dictionary<int, TaskCompletionSource<PagedResult<PagedPerson>>>();
        var provider = Substitute.For<IDataTableDataProvider<PagedPerson>>();
        provider.GetDataAsync(Arg.Any<DataTableQuery>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                var q = ci.Arg<DataTableQuery>();
                if (q.Page == 1)
                    return Task.FromResult(new PagedResult<PagedPerson>
                    { Items = Rows(1, 10, Total), TotalCount = Total, Page = 1, PageSize = 10 });
                var tcs = new TaskCompletionSource<PagedResult<PagedPerson>>();
                gates[q.Page] = tcs;
                return tcs.Task;
            });
        var cut = RenderProvider(provider);
        await cut.InvokeAsync(() => { });

        var first = cut.InvokeAsync(() => cut.Instance.GoToPageAsync(2));
        var second = cut.InvokeAsync(() => cut.Instance.GoToPageAsync(3));

        gates[3].SetResult(new PagedResult<PagedPerson> { Items = Rows(3, 10, Total), TotalCount = Total, Page = 3, PageSize = 10 });
        await second;
        gates[2].SetResult(new PagedResult<PagedPerson> { Items = Rows(2, 10, Total), TotalCount = Total, Page = 2, PageSize = 10 });
        await first;

        Names(cut)[0].Should().Be("Row 21", "page 3 was asked for last and must win");
        cut.Find("[aria-current='page']").GetAttribute("data-testid").Should().Be("pagination-page-3");
    }

    [Fact]
    public async Task LateResponseOfAnOlderPage_DoesNotReportItsPage()
    {
        var changed = new List<int>();
        var gates = new Dictionary<int, TaskCompletionSource<PagedResult<PagedPerson>>>();
        var provider = Substitute.For<IDataTableDataProvider<PagedPerson>>();
        provider.GetDataAsync(Arg.Any<DataTableQuery>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                var q = ci.Arg<DataTableQuery>();
                if (q.Page == 1)
                    return Task.FromResult(new PagedResult<PagedPerson>
                    { Items = Rows(1, 10, Total), TotalCount = Total, Page = 1, PageSize = 10 });
                var tcs = new TaskCompletionSource<PagedResult<PagedPerson>>();
                gates[q.Page] = tcs;
                return tcs.Task;
            });
        var cut = RenderProvider(provider, p => p.Add(c => c.PageChanged, Capture(this, changed)));
        await cut.InvokeAsync(() => { });

        var first = cut.InvokeAsync(() => cut.Instance.GoToPageAsync(2));
        var second = cut.InvokeAsync(() => cut.Instance.GoToPageAsync(3));
        gates[3].SetResult(new PagedResult<PagedPerson> { Items = Rows(3, 10, Total), TotalCount = Total, Page = 3, PageSize = 10 });
        await second;
        gates[2].SetResult(new PagedResult<PagedPerson> { Items = Rows(2, 10, Total), TotalCount = Total, Page = 2, PageSize = 10 });
        await first;
        await cut.InvokeAsync(() => { });

        changed.Should().NotContain(2).And.EndWith(3);
    }

    // ── Client-side mode ──────────────────────────────────────────

    [Fact]
    public void Page_ClientSide_SelectsThePage_AndClampsAfterTheItemsShrink()
    {
        var changed = new List<int>();
        var items = Enumerable.Range(1, 95).Select(i => new PagedPerson($"Row {i}", i)).ToList();
        var cut = Render<TmDataTable<PagedPerson>>(p =>
        {
            p.Add(c => c.Items, items);
            p.Add(c => c.DefaultPageSize, 10);
            p.Add(c => c.Page, 10);
            p.Add(c => c.PageChanged, Capture(this, changed));
            p.AddChildContent<TmDataTableColumn<PagedPerson>>(cp => cp
                .Add(c => c.Title, "Name").Add(c => c.PropertyName, "Name")
                .Add(c => c.Field, (Func<PagedPerson, object?>)(x => x.Name)));
        });
        Names(cut)[0].Should().Be("Row 91");

        var fewer = items.Take(42).ToList();
        cut.Render(p => p.Add(c => c.Items, fewer));

        cut.WaitForAssertion(() =>
        {
            Names(cut)[0].Should().Be("Row 41");
            changed.Should().Equal(5);
        });
    }

    // ── Accessibility ─────────────────────────────────────────────

    [Fact]
    public async Task Pager_MarksExactlyTheControlledPageAsCurrent()
    {
        var server = new FakeServer();
        var cut = RenderProvider(server.Provider, p => p.Add(c => c.Page, 3));
        await cut.InvokeAsync(() => { });

        var current = cut.FindAll("[aria-current='page']");
        current.Should().ContainSingle().Which.GetAttribute("data-testid").Should().Be("pagination-page-3");

        cut.Render(p => p.Add(c => c.Page, 5));
        await cut.InvokeAsync(() => { });

        cut.FindAll("[aria-current='page']").Should().ContainSingle()
            .Which.GetAttribute("data-testid").Should().Be("pagination-page-5");
    }
}
