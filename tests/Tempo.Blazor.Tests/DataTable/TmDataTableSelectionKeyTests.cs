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
    private const string SkipReason =
        "Fáze 8c (f5c242b6): TmDataTable ItemKey — docs/testmaster-upstream-2.19-inventory.md";

    private static readonly Guid Alpha = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid Beta = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Fact(Skip = SkipReason)]
    public void ItemKey_Parameter_Exists()
    {
        typeof(TmDataTable<StepRow>).GetProperty("ItemKey").Should().NotBeNull(
            "TmDataTable.ItemKey is the 2.19 stable row identity (DATATABLE-SELECTION-ITEM-KEY)");
        typeof(TmDataTable<StepRow>).GetProperty("ItemComparer").Should().BeNull(
            "ItemComparer IEqualityComparer<TItem> is rejected — key identity is ItemKey + EqualityComparer<object>.Default");
    }

    [Fact(Skip = SkipReason)]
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

    [Fact(Skip = SkipReason)]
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

    [Fact(Skip = SkipReason)]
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
            // Fáze 8c: p.Add(c => c.ItemKey, (StepRow row) => row.Id)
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

    private IRenderedComponent<TmDataTable<StepRow>> RenderKeyedTable(
        IReadOnlyList<StepRow> items,
        Action<IReadOnlyList<StepRow>>? onSelection = null)
        => Render<TmDataTable<StepRow>>(p =>
        {
            p.Add(c => c.Items, items);
            p.Add(c => c.Selectable, true);
            if (onSelection is not null)
                p.Add(c => c.OnSelectionChanged, EventCallback.Factory.Create<IReadOnlyList<StepRow>>(this, onSelection));
            // Fáze 8c: p.Add(c => c.ItemKey, (StepRow row) => row.Id)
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
