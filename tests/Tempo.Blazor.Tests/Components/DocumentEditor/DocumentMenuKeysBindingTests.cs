using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Tempo.Blazor.Components.DocumentEditor;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

/// <summary>Redesign plan 146c7e1b, phase 26: the one key-guard binding of the zoom pill and the alignment radio groups - attach / detach and the dispose race.</summary>
public sealed class DocumentMenuKeysBindingTests
{
    private sealed class FakeModule : IJSObjectReference
    {
        public List<string> Calls { get; } = [];
        public TaskCompletionSource? HoldAttach { get; set; }
        public bool Disposed { get; private set; }

        public async ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            Calls.Add(identifier);
            if (identifier == "attachMenuKeys" && HoldAttach is { } hold)
            {
                await hold.Task;
            }

            return default!;
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => InvokeAsync<TValue>(identifier, args);

        public ValueTask DisposeAsync()
        {
            Disposed = true;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class FakeRuntime(FakeModule module) : IJSRuntime
    {
        public TaskCompletionSource? HoldImport { get; set; }

        public async ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            if (HoldImport is { } hold)
            {
                await hold.Task;
            }

            return (TValue)(object)module;
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => InvokeAsync<TValue>(identifier, args);
    }

    [Fact]
    public async Task AttachThenDetach_CallsTheModule_AndKeepsItLoadedForTheNextAttach()
    {
        var module = new FakeModule();
        var binding = new DocumentMenuKeysBinding(new FakeRuntime(module));
        var root = new ElementReference("root-1");

        await binding.AttachAsync(root);
        await binding.DetachAsync();
        await binding.AttachAsync(root);

        module.Calls.Should().Equal("attachMenuKeys", "detachMenuKeys", "attachMenuKeys");
        module.Disposed.Should().BeFalse();
        await binding.DisposeAsync();
        module.Calls.Should().EndWith("detachMenuKeys");
        module.Disposed.Should().BeTrue();
    }

    [Fact]
    public async Task DisposedWhileTheModuleIsLoading_NeverAttaches_AndReleasesTheModule()
    {
        var module = new FakeModule();
        var runtime = new FakeRuntime(module) { HoldImport = new TaskCompletionSource() };
        var binding = new DocumentMenuKeysBinding(runtime);

        var attach = binding.AttachAsync(new ElementReference("root-1"));
        var dispose = binding.DisposeAsync().AsTask();
        runtime.HoldImport.SetResult();
        await attach;
        await dispose;

        module.Calls.Should().NotContain("attachMenuKeys", "a disposed component must not leave a listener behind");
        module.Disposed.Should().BeTrue("the module that arrived after the dispose is released here");
    }

    [Fact]
    public async Task DisposedDuringTheAttachCall_DetachesAgain_AndReleasesTheModule()
    {
        var module = new FakeModule { HoldAttach = new TaskCompletionSource() };
        var binding = new DocumentMenuKeysBinding(new FakeRuntime(module));

        var attach = binding.AttachAsync(new ElementReference("root-1"));
        var dispose = binding.DisposeAsync().AsTask();
        module.HoldAttach.SetResult();
        await attach;
        await dispose;

        module.Calls.Should().Contain("detachMenuKeys");
        module.Disposed.Should().BeTrue();
    }

    [Fact]
    public async Task AttachAfterDispose_IsANoOp()
    {
        var module = new FakeModule();
        var binding = new DocumentMenuKeysBinding(new FakeRuntime(module));
        await binding.DisposeAsync();

        await binding.AttachAsync(new ElementReference("root-1"));

        module.Calls.Should().BeEmpty();
    }
}
