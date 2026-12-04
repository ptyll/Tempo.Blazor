using FluentAssertions;
using Microsoft.AspNetCore.Components.Web;
using Tempo.Blazor.Components.DocumentEditor;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

/// <summary>Redesign plan 146c7e1b, phase 26 (decision DE-ALIGNMENT-RADIOGROUP): the WAI-ARIA radio group keys of the alignment rows.</summary>
public sealed class DocumentRadioGroupKeysTests
{
    [Theory]
    [InlineData("ArrowRight", 0, 3, 1)]
    [InlineData("ArrowDown", 1, 3, 2)]
    [InlineData("ArrowRight", 2, 3, 0)]
    [InlineData("ArrowLeft", 0, 3, 2)]
    [InlineData("ArrowUp", 2, 3, 1)]
    [InlineData("Home", 2, 3, 0)]
    [InlineData("End", 0, 3, 2)]
    public void Target_MovesWithAWrap(string key, int index, int count, int expected)
        => DocumentRadioGroupKeys.Target(key, index, count).Should().Be(expected);

    [Theory]
    [InlineData("Tab")]
    [InlineData("Enter")]
    [InlineData(" ")]
    [InlineData("Escape")]
    [InlineData("a")]
    [InlineData("PageDown")]
    public void Target_IgnoresEveryOtherKey(string key)
        => DocumentRadioGroupKeys.Target(key, 1, 3).Should().BeNull();

    [Fact]
    public void Target_IgnoresAnEmptyGroup()
        => DocumentRadioGroupKeys.Target("ArrowRight", 0, 0).Should().BeNull();

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    public void Target_LeavesAModifiedKeyToTheBrowser(bool ctrl, bool alt, bool meta)
        => DocumentRadioGroupKeys.Target(new KeyboardEventArgs { Key = "ArrowRight", CtrlKey = ctrl, AltKey = alt, MetaKey = meta }, 0, 3).Should().BeNull();
}
