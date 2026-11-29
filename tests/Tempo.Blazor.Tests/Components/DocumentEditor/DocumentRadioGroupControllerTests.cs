using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Tempo.Blazor.Components.DocumentEditor;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

/// <summary>
/// Redesign plan 146c7e1b, phase 29: the radio controller survives a group that is not rendered yet (a conditionally rendered group has a default
/// <see cref="ElementReference"/>, <c>Id == null</c>). It attaches the key guard at the FIRST render in which the group exists - not at the first render of the component -
/// and again for a group element that was re-created.
/// </summary>
public sealed class DocumentRadioGroupControllerTests
{
    private sealed class FakeModule : IJSObjectReference
    {
        public List<string?> Attached { get; } = [];
        public List<string?> Detached { get; } = [];

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            var root = args?.FirstOrDefault() as ElementReference?;
            if (identifier == "attachMenuKeys")
            {
                // The real module throws on an empty reference ("root.addEventListener of undefined"): the fake records the id so a test can see it was never sent.
                root?.Id.Should().NotBeNull("the key guard must never be attached to an empty element reference");
                Attached.Add(root?.Id);
            }
            else if (identifier == "detachMenuKeys")
            {
                Detached.Add(root?.Id);
            }

            return default;
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => InvokeAsync<TValue>(identifier, args);

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FakeRuntime(FakeModule module) : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => new((TValue)(object)module);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => InvokeAsync<TValue>(identifier, args);
    }

    private static (DocumentRadioGroupController Controller, FakeModule Module) Create(int count = 3)
    {
        var module = new FakeModule();
        return (new DocumentRadioGroupController(new FakeRuntime(module), count), module);
    }

    [Fact]
    public async Task AGroupThatIsNotRenderedYet_IsNotAttached_AtTheFirstRender()
    {
        var (controller, module) = Create();
        // Group stays default(ElementReference): the group is conditionally rendered and not in the DOM yet.

        await controller.AfterRenderAsync(firstRender: true, checkedIndex: 0);
        await controller.DisposeAsync();

        module.Attached.Should().BeEmpty("there is no element to attach the key guard to");
    }

    [Fact]
    public async Task TheGuard_AttachesAtTheFirstRenderInWhichTheGroupExists_AndOnlyOnce()
    {
        var (controller, module) = Create();
        await controller.AfterRenderAsync(firstRender: true, checkedIndex: 0);

        controller.Group = new ElementReference("group-1");
        await controller.AfterRenderAsync(firstRender: false, checkedIndex: 0);
        await controller.AfterRenderAsync(firstRender: false, checkedIndex: 1);
        await controller.AfterRenderAsync(firstRender: false, checkedIndex: 2);
        await controller.DisposeAsync();

        module.Attached.Should().Equal("group-1");
    }

    [Fact]
    public async Task AGroupElementThatWasRecreated_IsAttachedAgain()
    {
        var (controller, module) = Create();
        controller.Group = new ElementReference("group-1");
        await controller.AfterRenderAsync(firstRender: true, checkedIndex: 0);

        controller.Group = default; // the group left the DOM
        await controller.AfterRenderAsync(firstRender: false, checkedIndex: 0);
        controller.Group = new ElementReference("group-2"); // and came back as a new element
        await controller.AfterRenderAsync(firstRender: false, checkedIndex: 0);
        await controller.DisposeAsync();

        module.Attached.Should().Equal("group-1", "group-2");
    }

    [Fact]
    public async Task ARadioThatIsNotRendered_DoesNotThrow_AndTheFocusMoveStaysPendingForTheRenderThatHasIt()
    {
        var (controller, _) = Create();
        controller.Group = new ElementReference("group-1");
        // Radios[1] is a default ElementReference: the second radio is not rendered (a conditionally hidden tile).
        await controller.HandleKeyDownAsync(new KeyboardEventArgs { Key = "ArrowRight" }, index: 0, choose: _ => Task.CompletedTask);

        var act = async () => await controller.AfterRenderAsync(firstRender: false, checkedIndex: 1);

        await act.Should().NotThrowAsync();
        controller.HasPendingFocus.Should().BeTrue("the target radio does not exist yet: the focus move waits for the render that has it");
    }

    [Fact]
    public async Task ACheckedIndexOutsideTheRadios_IsIgnored()
    {
        var (controller, _) = Create(count: 2);
        controller.Group = new ElementReference("group-1");

        var act = async () =>
        {
            await controller.AfterRenderAsync(firstRender: false, checkedIndex: -1);
            await controller.AfterRenderAsync(firstRender: false, checkedIndex: 7);
        };

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task AGroupOfFewerRadiosThanTheArray_WrapsAtItsOwnCount()
    {
        var (controller, _) = Create(count: 7);
        var chosen = new List<int>();

        // Only 4 radios are visible (the short set of a phone): End is the 4th, ArrowRight on the last wraps to the first.
        await controller.HandleKeyDownAsync(new KeyboardEventArgs { Key = "End" }, index: 0, choose: i => { chosen.Add(i); return Task.CompletedTask; }, count: 4);
        await controller.HandleKeyDownAsync(new KeyboardEventArgs { Key = "ArrowRight" }, index: 3, choose: i => { chosen.Add(i); return Task.CompletedTask; }, count: 4);

        chosen.Should().Equal(3, 0);
    }
}
