using FluentAssertions;
using Tempo.Blazor.Components.DocumentEditor;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

/// <summary>Redesign 146c7e1b, phase 25: "Fit text column" settles on the first report or answer - it never stays armed for a later pinch to be taken for its result.</summary>
public sealed class DocumentTextColumnMemoryTests
{
    [Fact]
    public void AReportThatMovedThePercent_IsTheResult()
    {
        var memory = new DocumentTextColumnMemory();
        memory.Arm(40);

        memory.Report(40, isCustomPreset: true, isAnswer: false);
        memory.Pending.Should().BeTrue("a report that still carries the old percent is the stale one of the same render");

        memory.Report(57, isCustomPreset: true, isAnswer: false);
        memory.Pending.Should().BeFalse();
        memory.IsAt(57).Should().BeTrue();
        memory.IsAt(40).Should().BeFalse();
    }

    [Fact]
    public void TheCommandsAnswer_AtTheSamePercent_SettlesTheMemory()
    {
        var memory = new DocumentTextColumnMemory();
        memory.Arm(57);

        memory.Report(57, isCustomPreset: true, isAnswer: true);

        memory.Pending.Should().BeFalse("the page was already at the text column; the pending flag does not stay armed");
        memory.IsAt(57).Should().BeTrue();
    }

    [Fact]
    public void ALaterPinch_AfterTheAnswerSettled_IsNeverTakenForTheResult()
    {
        var memory = new DocumentTextColumnMemory();
        memory.Arm(57);
        memory.Report(57, isCustomPreset: true, isAnswer: true);

        memory.Report(82, isCustomPreset: true, isAnswer: false);

        memory.IsAt(82).Should().BeFalse();
        memory.Percent.Should().BeNull("the pinch ended the memory");
    }

    [Fact]
    public void AReport_WithANonCustomPreset_OrAZeroPercent_DoesNotSettle_ButAnAnswerLikeThatDisarms()
    {
        var memory = new DocumentTextColumnMemory();
        memory.Arm(40);

        memory.Report(60, isCustomPreset: false, isAnswer: false);
        memory.Report(0, isCustomPreset: true, isAnswer: false);
        memory.Pending.Should().BeTrue("a report that is no custom zoom settles nothing");
        memory.Percent.Should().BeNull();

        memory.Report(60, isCustomPreset: false, isAnswer: true);

        memory.Pending.Should().BeFalse("the command was refused or replaced: nothing stays armed for a later pinch");
        memory.Percent.Should().BeNull();
    }

    [Fact]
    public void TheAnswer_OverridesAnEarlierReportSinceTheArm()
    {
        var memory = new DocumentTextColumnMemory();
        memory.Arm(40);
        memory.Report(95, isCustomPreset: true, isAnswer: false);
        memory.Percent.Should().Be(95, "a pinch that landed before the answer was taken for the result ...");

        memory.Report(57, isCustomPreset: true, isAnswer: true);

        memory.Percent.Should().Be(57, "... and the answer is the last word");
        memory.IsAt(95).Should().BeFalse();
    }

    [Fact]
    public void AnAnswer_WithoutAnArm_IsIgnored()
    {
        var memory = new DocumentTextColumnMemory();

        memory.Report(57, isCustomPreset: true, isAnswer: true);

        memory.Percent.Should().BeNull();
    }

    [Fact]
    public void ACustomReportWithAnotherPercent_ClearsASettledMemory()
    {
        var memory = new DocumentTextColumnMemory();
        memory.Arm(40);
        memory.Report(57, isCustomPreset: true, isAnswer: true);

        memory.Report(57, isCustomPreset: true, isAnswer: false);
        memory.Percent.Should().Be(57, "the same percent keeps the memory");

        memory.Report(82, isCustomPreset: true, isAnswer: false);

        memory.Percent.Should().BeNull("a pinch or a button ended the text column");
    }

    [Fact]
    public void Forget_EmptiesTheMemory()
    {
        var memory = new DocumentTextColumnMemory();
        memory.Arm(40);
        memory.Report(57, isCustomPreset: true, isAnswer: false);

        memory.Forget();

        memory.Pending.Should().BeFalse();
        memory.Percent.Should().BeNull();
        memory.IsAt(57).Should().BeFalse();
    }
}
