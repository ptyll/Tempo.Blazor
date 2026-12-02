using Bunit;
using Bunit.TestDoubles;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Microsoft.Extensions.DependencyInjection;
using Tempo.Blazor.Components.Navigation;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Navigation;

/// <summary>
/// TDD tests for TmNavigationGuard.
/// </summary>
/// <remarks>
/// bUnit 1.38.5's <see cref="BunitNavigationManager"/> updates <c>Uri</c> synchronously for every
/// <c>NavigateTo</c> call regardless of whether a registered LocationChanging handler later calls
/// <c>PreventNavigation()</c> (the property write happens before the handler pipeline even runs).
/// The reliable signal for "was this navigation actually blocked" is
/// <see cref="BunitNavigationManager.History"/>, whose <c>State</c> is computed from the real
/// <c>NotifyLocationChangingAsync</c> pipeline — so these tests assert on history state rather than Uri.
/// </remarks>
public class TmNavigationGuardTests : LocalizationTestBase
{
    private BunitNavigationManager Nav => Services.GetRequiredService<NavigationManager>() as BunitNavigationManager
        ?? throw new InvalidOperationException("BunitNavigationManager not registered.");

    [Fact]
    public void Clean_InternalNavigation_IsNotBlocked()
    {
        var cut = Render<TmNavigationGuard>(p => p.Add(x => x.IsDirty, false));

        Nav.NavigateTo("/next-page");
        cut.WaitForState(() => Nav.History.Count > 0);

        Nav.History.First().State.Should().Be(NavigationState.Succeeded);
        cut.FindAll(".tm-dialog").Should().BeEmpty();
    }

    [Fact]
    public void Dirty_InternalNavigation_PreventsNavigationAndShowsConfirmDialog()
    {
        var cut = Render<TmNavigationGuard>(p => p.Add(x => x.IsDirty, true));

        Nav.NavigateTo("/next-page");
        cut.WaitForState(() => Nav.History.Count > 0);

        Nav.History.First().State.Should().Be(NavigationState.Prevented);
        cut.Find(".tm-dialog").Should().NotBeNull();
    }

    [Fact]
    public async Task Dirty_ConfirmLeave_ReissuesNavigationAndInvokesCallback()
    {
        var confirmed = false;
        var cut = Render<TmNavigationGuard>(p => p
            .Add(x => x.IsDirty, true)
            .Add(x => x.OnConfirmLeave, () => confirmed = true));

        Nav.NavigateTo("/next-page");
        cut.WaitForState(() => Nav.History.Count > 0);
        cut.Find(".tm-dialog").Should().NotBeNull();

        var okButton = cut.Find(".tm-dialog-btn-ok");
        await cut.InvokeAsync(() => okButton.Click());
        cut.WaitForState(() => Nav.History.Count > 1);

        Nav.History.First().State.Should().Be(NavigationState.Succeeded);
        confirmed.Should().BeTrue();
        cut.FindAll(".tm-dialog").Should().BeEmpty();
    }

    [Fact]
    public async Task Dirty_CancelLeave_StaysAndInvokesCallback()
    {
        var cancelled = false;
        var cut = Render<TmNavigationGuard>(p => p
            .Add(x => x.IsDirty, true)
            .Add(x => x.OnCancel, () => cancelled = true));

        Nav.NavigateTo("/next-page");
        cut.WaitForState(() => Nav.History.Count > 0);
        cut.Find(".tm-dialog").Should().NotBeNull();

        var cancelButton = cut.Find(".tm-dialog-btn-cancel");
        await cut.InvokeAsync(() => cancelButton.Click());

        cancelled.Should().BeTrue();
        cut.FindAll(".tm-dialog").Should().BeEmpty();
        Nav.History.Should().HaveCount(1, "cancelling must not re-issue a second navigation");
    }

    [Fact]
    public void Disabled_DirtyInternalNavigation_IsNotBlocked()
    {
        var cut = Render<TmNavigationGuard>(p => p
            .Add(x => x.IsDirty, true)
            .Add(x => x.Enabled, false));

        Nav.NavigateTo("/next-page");
        cut.WaitForState(() => Nav.History.Count > 0);

        Nav.History.First().State.Should().Be(NavigationState.Succeeded);
        cut.FindAll(".tm-dialog").Should().BeEmpty();
    }

    [Fact]
    public void IsDirtyCallback_TakesPrecedenceForGating()
    {
        var cut = Render<TmNavigationGuard>(p => p
            .Add(x => x.IsDirtyCallback, () => true));

        Nav.NavigateTo("/next-page");
        cut.WaitForState(() => Nav.History.Count > 0);

        Nav.History.First().State.Should().Be(NavigationState.Prevented);
        cut.Find(".tm-dialog").Should().NotBeNull();
    }

    [Fact]
    public void Suppress_BypassesGuardForNextNavigationOnly()
    {
        var cut = Render<TmNavigationGuard>(p => p.Add(x => x.IsDirty, true));

        cut.Instance.Suppress();
        Nav.NavigateTo("/first-target");
        cut.WaitForState(() => Nav.History.Count > 0);
        Nav.History.First().State.Should().Be(NavigationState.Succeeded, "Suppress() bypasses the very next navigation");
        cut.FindAll(".tm-dialog").Should().BeEmpty();

        // Suppress only bypasses the immediately-following navigation; the guard re-arms afterwards.
        Nav.NavigateTo("/second-target");
        cut.WaitForState(() => Nav.History.Count > 1);
        Nav.History.First().State.Should().Be(NavigationState.Prevented, "the guard must re-arm after consuming the suppression");
        cut.Find(".tm-dialog").Should().NotBeNull();
    }

    [Fact]
    public void CustomConfirmText_RendersInDialog()
    {
        var cut = Render<TmNavigationGuard>(p => p
            .Add(x => x.IsDirty, true)
            .Add(x => x.ConfirmTitle, "Custom title")
            .Add(x => x.ConfirmMessage, "Custom message")
            .Add(x => x.ConfirmLeaveText, "Go now")
            .Add(x => x.CancelText, "Stay here"));

        Nav.NavigateTo("/next-page");
        cut.WaitForState(() => Nav.History.Count > 0);

        cut.Find(".tm-dialog-title").TextContent.Should().Be("Custom title");
        cut.Find(".tm-dialog-message").TextContent.Should().Be("Custom message");
        cut.Find(".tm-dialog-btn-ok").TextContent.Should().Be("Go now");
        cut.Find(".tm-dialog-btn-cancel").TextContent.Should().Be("Stay here");
    }

    // ---- Circuit teardown: the JS interop of DisposeAsync is cancelled, not "disconnected" ----------------
    // Closing a Blazor Server circuit cancels the in-flight JS interop calls with a TaskCanceledException
    // (the JSRuntime fails the pending call), which is not a JSDisconnectedException. An uncaught one
    // surfaces as "Unhandled exception in circuit" (CircuitHost[111]) on every closed circuit.

    [Theory]
    [InlineData(CancelWhere.ModuleDisposeCall)]
    [InlineData(CancelWhere.ModuleDisposeAsync)]
    [InlineData(CancelWhere.Both)]
    public async Task DisposeAsync_WhenTheCircuitCancelsTheJsCalls_DoesNotThrow(CancelWhere where)
    {
        var module = new CancellingModule(where);
        Services.AddSingleton<IJSRuntime>(new ModuleRuntime(module));

        var cut = Render<TmNavigationGuard>(p => p.Add(x => x.IsDirty, true));
        module.Calls.Should().Contain("register", "the module is loaded after the first render");

        Func<Task> dispose = async () => await cut.Instance.DisposeAsync();

        await dispose.Should().NotThrowAsync();
        module.Calls.Should().Contain("dispose");
        module.ModuleDisposeAttempted.Should().BeTrue("the module is still released after a cancelled dispose call");
    }

    [Theory]
    [InlineData(typeof(JSDisconnectedException))]
    [InlineData(typeof(TaskCanceledException))]
    [InlineData(typeof(OperationCanceledException))]
    public async Task DisposeAsync_StopsListeningToNavigation_EvenWhenTheJsCallsFail(Type exceptionType)
    {
        var module = new CancellingModule(CancelWhere.Both, exceptionType);
        Services.AddSingleton<IJSRuntime>(new ModuleRuntime(module));
        var cut = Render<TmNavigationGuard>(p => p.Add(x => x.IsDirty, true));

        await cut.Instance.DisposeAsync();

        // The location-changing registration is released first: a dirty guard no longer blocks.
        Nav.NavigateTo("/after-dispose");
        Nav.History.First().State.Should().Be(NavigationState.Succeeded);
    }

    public enum CancelWhere { ModuleDisposeCall, ModuleDisposeAsync, Both }

    private sealed class ModuleRuntime(IJSObjectReference module) : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
            => ValueTask.FromResult((TValue)(object)module);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
            => InvokeAsync<TValue>(identifier, args);
    }

    private sealed class CancellingModule(CancelWhere where, Type? exceptionType = null) : IJSObjectReference
    {
        public List<string> Calls { get; } = [];
        public bool ModuleDisposeAttempted { get; private set; }

        private Exception Make() => (Exception)Activator.CreateInstance(
            exceptionType ?? typeof(TaskCanceledException),
            exceptionType == typeof(JSDisconnectedException) ? ["gone"] : [])!;

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            Calls.Add(identifier);
            if (identifier == "dispose" && where is CancelWhere.ModuleDisposeCall or CancelWhere.Both)
            {
                throw Make();
            }

            return ValueTask.FromResult(default(TValue)!);
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
            => InvokeAsync<TValue>(identifier, args);

        public ValueTask DisposeAsync()
        {
            ModuleDisposeAttempted = true;
            if (where is CancelWhere.ModuleDisposeAsync or CancelWhere.Both)
            {
                throw Make();
            }

            return ValueTask.CompletedTask;
        }
    }
}
