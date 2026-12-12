using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using NSubstitute;
using Tempo.Blazor.Components.DataTable;
using Tempo.Blazor.Interfaces;
using Tempo.Blazor.Models;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.DataTable;

/// <summary>
/// Public so NSubstitute can proxy <c>IDataTableDataProvider&lt;StepRow&gt;</c>.
/// </summary>
public sealed class StepRow
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
}

/// <summary>
/// Fáze 8a red repro (plan 48c82ec9). Un-skip in Fáze 8c
/// (<c>f5c242b6-e8d2-4de9-a78a-b85c18f43f15</c>) after
/// <c>TM-2.19-UPSTREAM-API</c> and pass <c>ItemKey = row =&gt; row.Id</c>
/// once that parameter exists. Class DTOs use reference equality in
/// <c>HashSet&lt;TItem&gt;</c>, so a provider reload of the same keys as new
/// instances drops the checkmarks (TestMaster SharedStepsList). A deleted
/// <c>Items</c> row must drop out of the selection; a <c>DataProvider</c>
/// page change must keep off-page keys.
/// </summary>
public class TmDataTableSelectionKeyTests : LocalizationTestBase
{
    private static readonly Guid Alpha = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid Beta = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Fact]
    public void ItemKey_Parameter_Exists()
    {
        typeof(TmDataTable<StepRow>).GetProperty("ItemKey").Should().NotBeNull(
            "TmDataTable.ItemKey is the 2.19 stable row identity (DATATABLE-SELECTION-ITEM-KEY)");
        typeof(TmDataTable<StepRow>).GetProperty("ItemComparer").Should().BeNull(
            "ItemComparer IEqualityComparer<TItem> is rejected — key identity is ItemKey + EqualityComparer<object>.Default");
    }

    [Fact]
    public void ReloadOfNewInstances_KeepsTheRowChecked_WhenItemKeyMatches()
    {
        var firstLoad = new List<StepRow>
        {
            new() { Id = Alpha, Name = "Open the dialog" },
            new() { Id = Beta, Name = "Assert" },
        };

        var cut = RenderKeyedTable(firstLoad);

        cut.FindAll("tbody tr td input[type='checkbox']")[0].Change(true);
        cut.FindAll("tbody tr td input[type='checkbox']")[0]
            .HasAttribute("checked").Should().BeTrue();

        var reloaded = new List<StepRow>
        {
            new() { Id = Alpha, Name = "Open the dialog" },
            new() { Id = Beta, Name = "Assert" },
        };
        SetItems(cut, reloaded);

        cut.FindAll("tbody tr td input[type='checkbox']")[0]
            .HasAttribute("checked").Should().BeTrue(
                "a provider that clones DTOs on read must not drop a checked row whose ItemKey still matches");
    }

    [Fact]
    public void DeletedItemsRow_DropsOutOfTheSelection()
    {
        var firstLoad = new List<StepRow>
        {
            new() { Id = Alpha, Name = "Open the dialog" },
            new() { Id = Beta, Name = "Assert" },
        };

        IReadOnlyList<StepRow>? lastSelection = null;
        var cut = RenderKeyedTable(firstLoad, onSelection: rows => lastSelection = rows);

        cut.FindAll("tbody tr td input[type='checkbox']")[0].Change(true);
        cut.FindAll("tbody tr td input[type='checkbox']")[1].Change(true);
        lastSelection.Should().HaveCount(2);

        SetItems(cut, [new() { Id = Beta, Name = "Assert" }]);

        cut.FindAll("tbody tr td input[type='checkbox']").Should().ContainSingle();
        cut.Find("tbody tr td input[type='checkbox']").HasAttribute("checked").Should().BeTrue(
            "the surviving Items row keeps its check");
        lastSelection.Should().ContainSingle(row => row.Id == Beta,
            "a deleted Items row is pruned from the selection (bulk bar / export must not keep a ghost count)");
        cut.FindAll(".tm-data-table-selection-bar").Should().ContainSingle(
            "one remaining selected Items row still shows the bulk bar");
    }

    [Fact]
    public async Task DataProvider_KeepsOffPageKeysAcrossPages()
    {
        var page1 = new List<StepRow>
        {
            new() { Id = Alpha, Name = "Page 1" },
        };
        var page2 = new List<StepRow>
        {
            new() { Id = Beta, Name = "Page 2" },
        };

        var provider = Substitute.For<IDataTableDataProvider<StepRow>>();
        provider.GetDataAsync(Arg.Any<DataTableQuery>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                var page = ci.Arg<DataTableQuery>().Page;
                var items = page <= 1 ? page1 : page2;
                return Task.FromResult(new PagedResult<StepRow>
                {
                    Items = items,
                    TotalCount = 2,
                    Page = page,
                    PageSize = 1,
                });
            });

        IReadOnlyList<StepRow>? lastSelection = null;
        var cut = Render<TmDataTable<StepRow>>(p =>
        {
            p.Add(c => c.DataProvider, provider);
            p.Add(c => c.Selectable, true);
            p.Add(c => c.DefaultPageSize, 1);
            p.Add(c => c.OnSelectionChanged, EventCallback.Factory.Create<IReadOnlyList<StepRow>>(this, rows => lastSelection = rows));
            p.Add(c => c.ItemKey, (StepRow row) => row.Id);
            p.AddChildContent<TmDataTableColumn<StepRow>>(cp => cp
                .Add(c => c.Title, "Name")
                .Add(c => c.PropertyName, "Name")
                .Add(c => c.Field, (Func<StepRow, object?>)(x => x.Name)));
        });
        await cut.InvokeAsync(() => { });

        cut.FindAll("tbody tr td input[type='checkbox']")[0].Change(true);
        lastSelection.Should().ContainSingle(row => row.Id == Alpha);

        await cut.InvokeAsync(() => cut.Instance.GoToPageAsync(2));

        cut.Find("tbody tr td input[type='checkbox']").HasAttribute("checked").Should().BeFalse(
            "page 2's row was never checked");
        lastSelection.Should().ContainSingle(row => row.Id == Alpha,
            "a DataProvider page change keeps off-page keys (last-seen instance)");
        cut.FindAll(".tm-data-table-selection-bar").Should().ContainSingle(
            "the off-page selection still counts in the bulk bar");
    }

    [Fact]
    public void ReloadOfNewInstances_EmitsTheNewestInstance()
    {
        var first = new StepRow { Id = Alpha, Name = "Open the dialog" };
        IReadOnlyList<StepRow>? lastSelection = null;
        var cut = RenderKeyedTable([first, new() { Id = Beta, Name = "Assert" }], rows => lastSelection = rows);

        cut.FindAll("tbody tr td input[type='checkbox']")[0].Change(true);
        lastSelection.Should().ContainSingle().Which.Should().BeSameAs(first);

        var reloaded = new StepRow { Id = Alpha, Name = "Open the dialog (v2)" };
        SetItems(cut, [reloaded, new() { Id = Beta, Name = "Assert" }]);

        lastSelection.Should().ContainSingle().Which.Should().BeSameAs(reloaded,
            "OnSelectionChanged must emit the newest instance with the matching key");
    }

    [Fact]
    public void InPlaceItemsMutation_ThenSearch_DoesNotSilentlyDropTheSelection()
    {
        var items = new List<StepRow>
        {
            new() { Id = Alpha, Name = "Open the dialog" },
            new() { Id = Beta, Name = "Assert" },
        };
        var events = 0;
        IReadOnlyList<StepRow>? lastSelection = null;
        var cut = RenderKeyedTable(items, rows =>
        {
            lastSelection = rows;
            events++;
        });

        cut.FindAll("tbody tr td input[type='checkbox']")[0].Change(true);
        cut.FindAll("tbody tr td input[type='checkbox']")[1].Change(true);
        var afterCheck = events;
        lastSelection.Should().HaveCount(2);

        items.RemoveAt(0);
        cut.Find("input[type='search']").Input("Assert");

        lastSelection.Should().HaveCount(2,
            "search must not prune a key that left Items in place — that is a silent drop");
        events.Should().Be(afterCheck,
            "search must not fire OnSelectionChanged just because the host mutated Items in place");
        cut.FindAll(".tm-data-table-selection-bar").Should().ContainSingle();
        cut.Find(".tm-data-table-selection-bar").TextContent.Should().Contain("2");
    }

    [Fact]
    public async Task HeaderCheckbox_OnPage2_IsNeitherCheckedNorIndeterminate_AndBulkBarShowsOne()
    {
        var items = new List<StepRow>
        {
            new() { Id = Alpha, Name = "Page 1" },
            new() { Id = Beta, Name = "Page 2" },
        };
        var cut = RenderKeyedPagedTable(items);

        cut.FindAll("tbody tr td input[type='checkbox']")[0].Change(true);
        await cut.InvokeAsync(() => cut.Instance.GoToPageAsync(2));

        var header = cut.Find("thead input[type='checkbox']");
        header.HasAttribute("checked").Should().BeFalse(
            "page 2's header is not checked just because page 1 is selected");
        JSInterop.Invocations
            .Where(call => call.Identifier == "tmDataTable.setIndeterminate")
            .Select(call => call.Arguments[1])
            .Last().Should().Be(false,
                "page 2 has no mixed displayed selection, so the header is not indeterminate");
        cut.Find(".tm-data-table-selection-bar").TextContent.Should().Contain("1");
    }

    [Fact]
    public async Task HeaderUncheck_WithItemKey_KeepsOtherPageKeys()
    {
        var items = new List<StepRow>
        {
            new() { Id = Alpha, Name = "Page 1" },
            new() { Id = Beta, Name = "Page 2" },
        };
        IReadOnlyList<StepRow>? lastSelection = null;
        var cut = RenderKeyedPagedTable(items, rows => lastSelection = rows);

        cut.FindAll("tbody tr td input[type='checkbox']")[0].Change(true);
        await cut.InvokeAsync(() => cut.Instance.GoToPageAsync(2));
        cut.FindAll("tbody tr td input[type='checkbox']")[0].Change(true);
        lastSelection.Should().HaveCount(2);

        cut.Find("thead input[type='checkbox']").Change(false);

        lastSelection.Should().ContainSingle(row => row.Id == Alpha,
            "header uncheck with ItemKey deselects only the displayed page");
        cut.Find(".tm-data-table-selection-bar").TextContent.Should().Contain("1");
    }

    [Fact]
    public void RuntimeItemKeyChange_MergesDuplicateKeys_AndRaisesTheEvent()
    {
        var alpha = new StepRow { Id = Alpha, Name = "Open" };
        var beta = new StepRow { Id = Beta, Name = "Assert" };
        IReadOnlyList<StepRow>? lastSelection = null;
        var events = 0;
        var cut = Render<TmDataTable<StepRow>>(p =>
        {
            p.Add(c => c.Items, new List<StepRow> { alpha, beta });
            p.Add(c => c.Selectable, true);
            p.Add(c => c.OnSelectionChanged, EventCallback.Factory.Create<IReadOnlyList<StepRow>>(this, rows =>
            {
                lastSelection = rows;
                events++;
            }));
            p.Add(c => c.ItemKey, (StepRow row) => row.Id);
            p.AddChildContent<TmDataTableColumn<StepRow>>(cp => cp
                .Add(c => c.Title, "Name")
                .Add(c => c.PropertyName, "Name")
                .Add(c => c.Field, (Func<StepRow, object?>)(x => x.Name)));
        });

        cut.FindAll("tbody tr td input[type='checkbox']")[0].Change(true);
        cut.FindAll("tbody tr td input[type='checkbox']")[1].Change(true);
        var afterCheck = events;

        cut.InvokeAsync(() => cut.Instance.SetParametersAsync(
                ParameterView.FromDictionary(new Dictionary<string, object?>
                {
                    [nameof(TmDataTable<StepRow>.ItemKey)] = (Func<StepRow, object>)(_ => "same"),
                })))
            .GetAwaiter().GetResult();

        events.Should().BeGreaterThan(afterCheck);
        lastSelection.Should().ContainSingle(
            "duplicate new keys merge; the second selected row collapses onto the first key");
    }

    [Fact]
    public void RuntimeItemKeyChange_NullKeyDropsTheRow()
    {
        var alpha = new StepRow { Id = Alpha, Name = "Open" };
        var beta = new StepRow { Id = Beta, Name = "Assert" };
        IReadOnlyList<StepRow>? lastSelection = null;
        var cut = RenderKeyedTable([alpha, beta], rows => lastSelection = rows);

        cut.FindAll("tbody tr td input[type='checkbox']")[0].Change(true);
        cut.FindAll("tbody tr td input[type='checkbox']")[1].Change(true);

        cut.InvokeAsync(() => cut.Instance.SetParametersAsync(
                ParameterView.FromDictionary(new Dictionary<string, object?>
                {
                    [nameof(TmDataTable<StepRow>.ItemKey)] = (Func<StepRow, object>)(row => row.Id == Alpha ? null! : row.Id),
                })))
            .GetAwaiter().GetResult();

        lastSelection.Should().ContainSingle(row => row.Id == Beta,
            "a null key drops the row from the rebuilt set");
    }

    [Fact]
    public void WithoutItemKey_NewClassCopiesLoseTheCheck()
    {
        var first = new StepRow { Id = Alpha, Name = "Open the dialog" };
        var cut = Render<TmDataTable<StepRow>>(p =>
        {
            p.Add(c => c.Items, new List<StepRow> { first, new() { Id = Beta, Name = "Assert" } });
            p.Add(c => c.Selectable, true);
            p.AddChildContent<TmDataTableColumn<StepRow>>(cp => cp
                .Add(c => c.Title, "Name")
                .Add(c => c.PropertyName, "Name")
                .Add(c => c.Field, (Func<StepRow, object?>)(x => x.Name)));
        });

        cut.FindAll("tbody tr td input[type='checkbox']")[0].Change(true);
        cut.FindAll("tbody tr td input[type='checkbox']")[0].HasAttribute("checked").Should().BeTrue();

        SetItems(cut, [new() { Id = Alpha, Name = "Open the dialog" }, new() { Id = Beta, Name = "Assert" }]);

        cut.FindAll("tbody tr td input[type='checkbox']")[0].HasAttribute("checked").Should().BeFalse(
            "without ItemKey a class DTO copy is a new reference and loses the check");
    }

    [Fact]
    public void WithoutItemKey_HeaderUncheckClearsTheEntireSelection()
    {
        IReadOnlyList<StepRow>? lastSelection = null;
        var cut = Render<TmDataTable<StepRow>>(p =>
        {
            p.Add(c => c.Items, new List<StepRow>
            {
                new() { Id = Alpha, Name = "Open the dialog" },
                new() { Id = Beta, Name = "Assert" },
            });
            p.Add(c => c.Selectable, true);
            p.Add(c => c.OnSelectionChanged, EventCallback.Factory.Create<IReadOnlyList<StepRow>>(this, rows => lastSelection = rows));
            p.AddChildContent<TmDataTableColumn<StepRow>>(cp => cp
                .Add(c => c.Title, "Name")
                .Add(c => c.PropertyName, "Name")
                .Add(c => c.Field, (Func<StepRow, object?>)(x => x.Name)));
        });

        cut.FindAll("tbody tr td input[type='checkbox']")[0].Change(true);
        cut.FindAll("tbody tr td input[type='checkbox']")[1].Change(true);
        lastSelection.Should().HaveCount(2);

        cut.Find("thead input[type='checkbox']").Change(false);
        lastSelection.Should().BeEmpty("without ItemKey header uncheck clears the entire selection");
        cut.FindAll(".tm-data-table-selection-bar").Should().BeEmpty();
    }

    [Fact]
    public async Task ReloadAsync_WithDataProvider_KeepsTheSelection()
    {
        var original = new StepRow { Id = Alpha, Name = "Open" };
        var clone = new StepRow { Id = Alpha, Name = "Open" };
        var load = 0;
        IReadOnlyList<StepRow>? lastSelection = null;

        var provider = Substitute.For<IDataTableDataProvider<StepRow>>();
        provider.GetDataAsync(Arg.Any<DataTableQuery>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                load++;
                var item = load == 1 ? original : clone;
                return Task.FromResult(new PagedResult<StepRow>
                {
                    Items = [item],
                    TotalCount = 1,
                    Page = 1,
                    PageSize = 10,
                });
            });

        var cut = Render<TmDataTable<StepRow>>(p =>
        {
            p.Add(c => c.DataProvider, provider);
            p.Add(c => c.Selectable, true);
            p.Add(c => c.OnSelectionChanged, EventCallback.Factory.Create<IReadOnlyList<StepRow>>(this, rows => lastSelection = rows));
            p.Add(c => c.ItemKey, (StepRow row) => row.Id);
            p.AddChildContent<TmDataTableColumn<StepRow>>(cp => cp
                .Add(c => c.Title, "Name")
                .Add(c => c.PropertyName, "Name")
                .Add(c => c.Field, (Func<StepRow, object?>)(x => x.Name)));
        });
        await cut.InvokeAsync(() => { });

        cut.Find("tbody tr td input[type='checkbox']").Change(true);
        lastSelection.Should().ContainSingle().Which.Should().BeSameAs(original);

        await cut.InvokeAsync(() => cut.Instance.ReloadAsync());

        cut.Find("tbody tr td input[type='checkbox']").HasAttribute("checked").Should().BeTrue();
        lastSelection.Should().ContainSingle().Which.Should().BeSameAs(clone,
            "ReloadAsync keeps the key and emits the newest provider instance");
    }

    private IRenderedComponent<TmDataTable<StepRow>> RenderKeyedPagedTable(
        IReadOnlyList<StepRow> items,
        Action<IReadOnlyList<StepRow>>? onSelection = null)
        => Render<TmDataTable<StepRow>>(p =>
        {
            p.Add(c => c.Items, items);
            p.Add(c => c.Selectable, true);
            p.Add(c => c.DefaultPageSize, 1);
            if (onSelection is not null)
                p.Add(c => c.OnSelectionChanged, EventCallback.Factory.Create<IReadOnlyList<StepRow>>(this, onSelection));
            p.Add(c => c.ItemKey, (StepRow row) => row.Id);
            p.AddChildContent<TmDataTableColumn<StepRow>>(cp => cp
                .Add(c => c.Title, "Name")
                .Add(c => c.PropertyName, "Name")
                .Add(c => c.Field, (Func<StepRow, object?>)(x => x.Name)));
        });

    private IRenderedComponent<TmDataTable<StepRow>> RenderKeyedTable(
        IReadOnlyList<StepRow> items,
        Action<IReadOnlyList<StepRow>>? onSelection = null)
        => Render<TmDataTable<StepRow>>(p =>
        {
            p.Add(c => c.Items, items);
            p.Add(c => c.Selectable, true);
            if (onSelection is not null)
                p.Add(c => c.OnSelectionChanged, EventCallback.Factory.Create<IReadOnlyList<StepRow>>(this, onSelection));
            p.Add(c => c.ItemKey, (StepRow row) => row.Id);
            p.AddChildContent<TmDataTableColumn<StepRow>>(cp => cp
                .Add(c => c.Title, "Name")
                .Add(c => c.PropertyName, "Name")
                .Add(c => c.Field, (Func<StepRow, object?>)(x => x.Name)));
        });

    private static void SetItems(IRenderedComponent<TmDataTable<StepRow>> cut, IReadOnlyList<StepRow> items)
    {
        // bUnit 2 dropped SetParametersAndRender; a partial SetParametersAsync leaves the rest.
        cut.InvokeAsync(() => cut.Instance.SetParametersAsync(
                ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(TmDataTable<StepRow>.Items)] = items })))
            .GetAwaiter().GetResult();
    }
}
