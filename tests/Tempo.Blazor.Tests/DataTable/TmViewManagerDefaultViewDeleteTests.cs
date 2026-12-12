using Bunit;
using FluentAssertions;
using NSubstitute;
using Tempo.Blazor.Components.DataTable;
using Tempo.Blazor.Interfaces;
using Tempo.Blazor.Models;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.DataTable;

/// <summary>
/// Fáze 8a red repro (plan 48c82ec9). Un-skip in Fáze 8c
/// (<c>f5c242b6-e8d2-4de9-a78a-b85c18f43f15</c>) after
/// <c>TM-2.19-UPSTREAM-API</c>. Default views are deletable today
/// (<c>CanDeleteView =&gt; CanEditView</c>) — 8c hides the button.
/// A typed <c>DataTableViewOperationException</c> (<c>Tempo.Blazor.Models</c>,
/// next to <c>DataTableView</c>) surfaces <c>UserMessage</c> verbatim; other
/// exceptions stay on <c>TmViewManager_DeleteError</c>. Neutral fixture text:
/// <c>"409: view in use"</c>.
/// </summary>
public class TmViewManagerDefaultViewDeleteTests : LocalizationTestBase
{
    private const string SkipReason =
        "Fáze 8c (f5c242b6): TmViewManager default-view delete — docs/testmaster-upstream-2.19-inventory.md";

    private const string TestViewContext = "test-context";
    private const string TestUserId = "test-user";
    private const string ConflictMessage = "409: view in use";

    [Fact(Skip = SkipReason)]
    public async Task DefaultView_HasNoDeleteButton()
    {
        var cut = Render<TmViewManager>(p => p
            .Add(c => c.Provider, BuildProvider())
            .Add(c => c.ViewContext, TestViewContext)
            .Add(c => c.CurrentUserId, TestUserId));

        await cut.InvokeAsync(() => { });
        cut.Find(".tm-view-manager-toggle").Click();

        cut.FindAll(".tm-view-delete-btn").Should().ContainSingle(
            "the default view hides Delete (same pattern as Set-default); only the non-default view is deletable (VIEWMANAGER-DEFAULT-VIEW-DELETE)");
        cut.Find(".tm-view-delete-btn").GetAttribute("aria-label").Should().Contain("Active Only");
        cut.FindAll(".tm-view-item-row").Should().HaveCount(2,
            "the default row stays in the list — it is not removed, its trash is");
    }

    [Fact(Skip = SkipReason)]
    public async Task DeleteView_WhenProviderThrowsTypedException_SurfacesUserMessage()
    {
        var provider = BuildProvider();
        // Fáze 8c: throw new DataTableViewOperationException("409: view in use")
        // (type lives in Tempo.Blazor.Models next to DataTableView). Until then this
        // InvalidOperationException is rewritten to TmViewManager_DeleteError — the body is RED on purpose.
        provider.DeleteViewAsync(
                Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(_ => throw new InvalidOperationException(ConflictMessage));

        var cut = Render<TmViewManager>(p => p
            .Add(c => c.Provider, provider)
            .Add(c => c.ViewContext, TestViewContext)
            .Add(c => c.CurrentUserId, TestUserId));

        await cut.InvokeAsync(() => { });
        cut.Find(".tm-view-manager-toggle").Click();
        cut.FindAll(".tm-view-delete-btn")[0].Click();
        await cut.InvokeAsync(() => { });

        cut.Find(".tm-view-error").TextContent.Should().Contain(ConflictMessage,
            "DataTableViewOperationException.UserMessage must reach the panel verbatim (VIEWMANAGER-DELETE-ERROR-TEXT), not TmViewManager_DeleteError");
    }

    private static IDataTableViewProvider BuildProvider()
    {
        var provider = Substitute.For<IDataTableViewProvider>();
        provider.GetViewsAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IEnumerable<DataTableView>>(
            [
                new() { Id = "v1", Name = "All Items", Scope = ViewScope.Personal, IsDefault = true, CreatedBy = TestUserId },
                new() { Id = "v2", Name = "Active Only", Scope = ViewScope.Personal, IsDefault = false, CreatedBy = TestUserId },
            ]));
        provider.DeleteViewAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        return provider;
    }
}
