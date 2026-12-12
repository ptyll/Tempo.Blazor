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
    private const string TestViewContext = "test-context";
    private const string TestUserId = "test-user";
    private const string ConflictMessage = "409: view in use";

    [Fact]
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

    [Fact]
    public async Task DeleteView_WhenProviderThrowsTypedException_SurfacesUserMessage()
    {
        var provider = BuildProvider();
        provider.DeleteViewAsync(
                Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(_ => throw new DataTableViewOperationException(ConflictMessage));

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

    [Fact]
    public async Task DeleteView_WhenProviderThrowsGenericException_ShowsLocalizedError_Not409()
    {
        var provider = BuildProvider();
        provider.DeleteViewAsync(
                Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(_ => throw new InvalidOperationException("409: view in use"));

        var cut = Render<TmViewManager>(p => p
            .Add(c => c.Provider, provider)
            .Add(c => c.ViewContext, TestViewContext)
            .Add(c => c.CurrentUserId, TestUserId));

        await cut.InvokeAsync(() => { });
        cut.Find(".tm-view-manager-toggle").Click();
        cut.FindAll(".tm-view-delete-btn")[0].Click();
        await cut.InvokeAsync(() => { });

        var text = cut.Find(".tm-view-error").TextContent;
        text.Should().Be("Failed to delete view");
        text.Should().NotContain("409");
    }

    [Fact]
    public async Task DeleteView_BlankUserMessage_FallsBackToLocalizedError()
    {
        var provider = BuildProvider();
        provider.DeleteViewAsync(
                Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(_ => throw new DataTableViewOperationException("   "));

        var cut = Render<TmViewManager>(p => p
            .Add(c => c.Provider, provider)
            .Add(c => c.ViewContext, TestViewContext)
            .Add(c => c.CurrentUserId, TestUserId));

        await cut.InvokeAsync(() => { });
        cut.Find(".tm-view-manager-toggle").Click();
        cut.FindAll(".tm-view-delete-btn")[0].Click();
        await cut.InvokeAsync(() => { });

        cut.Find(".tm-view-error").TextContent.Should().Be("Failed to delete view");
    }

    [Fact]
    public async Task SaveView_WhenProviderThrowsTypedException_SurfacesUserMessage()
    {
        var provider = BuildProvider();
        provider.SaveViewAsync(
                Arg.Any<string>(), Arg.Any<DataTableView>(), Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromException<DataTableView>(new DataTableViewOperationException(ConflictMessage)));

        var cut = OpenCreateModal(provider);
        cut.Find("input[type=text]").Change("Failing View");
        cut.Find(".tm-modal-footer .tm-btn-primary").Click();
        await cut.InvokeAsync(() => { });
        cut.Find(".tm-view-manager-toggle").Click();

        cut.Find(".tm-view-error").TextContent.Should().Contain(ConflictMessage);
    }

    [Fact]
    public async Task SaveView_WhenProviderThrowsGenericException_ShowsLocalizedError()
    {
        var provider = BuildProvider();
        provider.SaveViewAsync(
                Arg.Any<string>(), Arg.Any<DataTableView>(), Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromException<DataTableView>(new InvalidOperationException("409: view in use")));

        var cut = OpenCreateModal(provider);
        cut.Find("input[type=text]").Change("Failing View");
        cut.Find(".tm-modal-footer .tm-btn-primary").Click();
        await cut.InvokeAsync(() => { });
        cut.Find(".tm-view-manager-toggle").Click();

        var text = cut.Find(".tm-view-error").TextContent;
        text.Should().Be("Failed to save view");
        text.Should().NotContain("409");
    }

    [Fact]
    public async Task SaveView_BlankUserMessage_FallsBackToLocalizedError()
    {
        var provider = BuildProvider();
        provider.SaveViewAsync(
                Arg.Any<string>(), Arg.Any<DataTableView>(), Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromException<DataTableView>(new DataTableViewOperationException("")));

        var cut = OpenCreateModal(provider);
        cut.Find("input[type=text]").Change("Failing View");
        cut.Find(".tm-modal-footer .tm-btn-primary").Click();
        await cut.InvokeAsync(() => { });
        cut.Find(".tm-view-manager-toggle").Click();

        cut.Find(".tm-view-error").TextContent.Should().Be("Failed to save view");
    }

    [Fact]
    public async Task SetDefault_WhenProviderThrowsTypedException_SurfacesUserMessage()
    {
        var provider = BuildProvider();
        provider.SetDefaultViewAsync(
                Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(_ => throw new DataTableViewOperationException(ConflictMessage));

        var cut = RenderSetDefault(provider);
        cut.Find(".tm-view-set-default-btn").Click();
        await cut.InvokeAsync(() => { });

        cut.Find(".tm-view-error").TextContent.Should().Contain(ConflictMessage);
    }

    [Fact]
    public async Task SetDefault_WhenProviderThrowsGenericException_ShowsLocalizedError()
    {
        var provider = BuildProvider();
        provider.SetDefaultViewAsync(
                Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(_ => throw new InvalidOperationException("409: view in use"));

        var cut = RenderSetDefault(provider);
        cut.Find(".tm-view-set-default-btn").Click();
        await cut.InvokeAsync(() => { });

        var text = cut.Find(".tm-view-error").TextContent;
        text.Should().Be("Could not set the default view.");
        text.Should().NotContain("409");
    }

    [Fact]
    public async Task SetDefault_BlankUserMessage_FallsBackToLocalizedError()
    {
        var provider = BuildProvider();
        provider.SetDefaultViewAsync(
                Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(_ => throw new DataTableViewOperationException(" "));

        var cut = RenderSetDefault(provider);
        cut.Find(".tm-view-set-default-btn").Click();
        await cut.InvokeAsync(() => { });

        cut.Find(".tm-view-error").TextContent.Should().Be("Could not set the default view.");
    }

    private IRenderedComponent<TmViewManager> OpenCreateModal(IDataTableViewProvider provider)
    {
        var cut = Render<TmViewManager>(p => p
            .Add(c => c.Provider, provider)
            .Add(c => c.ViewContext, TestViewContext)
            .Add(c => c.CurrentUserId, TestUserId)
            .Add(c => c.AvailableColumns,
                new List<ViewColumnInfo> { new() { Key = "col1", Title = "Column 1", Visible = true } }));
        cut.InvokeAsync(() => { }).GetAwaiter().GetResult();
        cut.Find(".tm-view-manager-toggle").Click();
        cut.Find(".tm-btn-primary").Click();
        return cut;
    }

    private IRenderedComponent<TmViewManager> RenderSetDefault(IDataTableViewProvider provider)
    {
        var cut = Render<TmViewManager>(p => p
            .Add(c => c.Provider, provider)
            .Add(c => c.ViewContext, TestViewContext)
            .Add(c => c.CurrentUserId, TestUserId)
            .Add(c => c.AllowSetDefault, true));
        cut.InvokeAsync(() => { }).GetAwaiter().GetResult();
        cut.Find(".tm-view-manager-toggle").Click();
        return cut;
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
