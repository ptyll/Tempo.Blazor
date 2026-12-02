using Bunit;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Tempo.Blazor.Components.AI;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.AI;

/// <summary>
/// Circuit teardown of <see cref="TmAiConversation"/> (decision <c>DISPOSE-JS-CANCELLATION</c>): a closing circuit cancels the
/// JS interop calls still in flight with a <see cref="TaskCanceledException"/>, which must not escape
/// <c>DisposeAsync</c> ("Unhandled exception in circuit"). The module is still released.
/// </summary>
public sealed class TmAiConversationDisposeTests : LocalizationTestBase
{
    [Theory]
    [InlineData(typeof(TaskCanceledException), true, false)]
    [InlineData(typeof(TaskCanceledException), false, true)]
    [InlineData(typeof(TaskCanceledException), true, true)]
    [InlineData(typeof(OperationCanceledException), true, true)]
    [InlineData(typeof(JSDisconnectedException), true, true)]
    public async Task DisposeAsync_WhenTheCircuitCancelsTheJsCalls_DoesNotThrow(Type exceptionType, bool detachThrows, bool moduleDisposeThrows)
    {
        var module = new FailingModule(exceptionType, detachThrows, moduleDisposeThrows);
        Services.AddSingleton<IJSRuntime>(new ModuleRuntime(module));

        var cut = Render<TmAiConversation>(parameters => parameters
            .Add(component => component.Messages, TmAiConversationTests.Conversation(1)));
        module.Calls.Should().Contain("attach", "the transcript attaches its scroll observer after the first render");

        Func<Task> dispose = async () => await cut.Instance.DisposeAsync();

        await dispose.Should().NotThrowAsync();
        module.Calls.Should().Contain("detach");
        module.ModuleDisposeAttempted.Should().BeTrue("the module is released even when the detach was cancelled");
    }

    private sealed class ModuleRuntime(IJSObjectReference module) : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
            => ValueTask.FromResult((TValue)(object)module);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
            => InvokeAsync<TValue>(identifier, args);
    }

    private sealed class FailingModule(Type exceptionType, bool detachThrows, bool moduleDisposeThrows) : IJSObjectReference
    {
        public List<string> Calls { get; } = [];

        public bool ModuleDisposeAttempted { get; private set; }

        private Exception Make() => (Exception)Activator.CreateInstance(
            exceptionType, exceptionType == typeof(JSDisconnectedException) ? ["gone"] : [])!;

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            Calls.Add(identifier);
            if (identifier == "detach" && detachThrows)
            {
                throw Make();
            }

            return ValueTask.FromResult(identifier == "isNearBottom" ? (TValue)(object)true : default(TValue)!);
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
            => InvokeAsync<TValue>(identifier, args);

        public ValueTask DisposeAsync()
        {
            ModuleDisposeAttempted = true;
            if (moduleDisposeThrows)
            {
                throw Make();
            }

            return ValueTask.CompletedTask;
        }
    }
}
