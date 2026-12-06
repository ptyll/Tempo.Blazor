using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Tempo.Blazor.Components.Feedback;
using Tempo.Blazor.Services;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Feedback;

/// <summary>TDD tests for TmToast and TmToastContainer.</summary>
public class TmToastTests : LocalizationTestBase
{
    public TmToastTests()
    {
        Services.AddScoped<ToastService>();
    }

    // ── TmToastContainer rendering ──

    [Fact]
    public void Container_Renders_WhenNoToasts_IsEmpty()
    {
        var cut = Render<TmToastContainer>();
        cut.FindAll(".tm-toast").Should().BeEmpty();
    }

    [Fact]
    public void Container_Renders_Toast_WhenServiceShowsCalled()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowSuccess("Hello!");
        cut.Render();

        cut.FindAll(".tm-toast").Should().HaveCount(1);
    }

    [Fact]
    public void Container_Renders_ToastMessage()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowInfo("Test message");
        cut.Render();

        cut.Find(".tm-toast-message").TextContent.Trim().Should().Be("Test message");
    }

    [Fact]
    public void Container_Renders_ToastTitle_WhenProvided()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowSuccess("Body", "Title Here");
        cut.Render();

        cut.Find(".tm-toast-title").TextContent.Trim().Should().Be("Title Here");
    }

    [Fact]
    public void Container_NoTitle_WhenNotProvided()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowSuccess("Body only");
        cut.Render();

        cut.FindAll(".tm-toast-title").Should().BeEmpty();
    }

    [Fact]
    public void Container_SeverityClass_Success()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowSuccess("OK");
        cut.Render();

        cut.Find(".tm-toast").ClassList.Should().Contain("tm-toast--success");
    }

    [Fact]
    public void Container_SeverityClass_Error()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowError("Fail");
        cut.Render();

        cut.Find(".tm-toast").ClassList.Should().Contain("tm-toast--error");
    }

    [Fact]
    public void Container_SeverityClass_Warning()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowWarning("Careful");
        cut.Render();

        cut.Find(".tm-toast").ClassList.Should().Contain("tm-toast--warning");
    }

    [Fact]
    public void Container_SeverityClass_Info()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowInfo("FYI");
        cut.Render();

        cut.Find(".tm-toast").ClassList.Should().Contain("tm-toast--info");
    }

    [Fact]
    public void Container_PositionClass_TopRight()
    {
        var cut = Render<TmToastContainer>(p => p.Add(c => c.Position, ToastPosition.TopRight));
        cut.Find(".tm-toast-container").ClassList.Should().Contain("tm-toast-container--top-right");
    }

    [Fact]
    public void Container_PositionClass_BottomLeft()
    {
        var cut = Render<TmToastContainer>(p => p.Add(c => c.Position, ToastPosition.BottomLeft));
        cut.Find(".tm-toast-container").ClassList.Should().Contain("tm-toast-container--bottom-left");
    }

    [Fact]
    public void Container_DismissButton_RemovesToast()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowSuccess("Bye");
        cut.Render();
        cut.FindAll(".tm-toast").Should().HaveCount(1);

        cut.Find(".tm-toast-dismiss").Click();
        cut.Render();

        cut.FindAll(".tm-toast").Should().BeEmpty();
    }

    [Fact]
    public void Container_MaxVisible_LimitsRenderedToasts()
    {
        var cut = Render<TmToastContainer>(p => p.Add(c => c.MaxVisible, 2));
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowSuccess("One");
        svc.ShowInfo("Two");
        svc.ShowWarning("Three");
        cut.Render();

        // Only 2 should be visible (most recent)
        cut.FindAll(".tm-toast").Count.Should().BeLessThanOrEqualTo(2);
    }

    [Fact]
    public void Container_MultipleToasts_RendersAll()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowSuccess("One");
        svc.ShowError("Two");
        cut.Render();

        cut.FindAll(".tm-toast").Should().HaveCount(2);
    }

    [Fact]
    public void Container_HasIcon_PerSeverity()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowSuccess("With icon");
        cut.Render();

        cut.FindAll(".tm-toast-icon").Should().NotBeEmpty();
    }

    [Fact]
    public void Container_HasProgressBar()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowInfo("Progress");
        cut.Render();

        cut.FindAll(".tm-toast-progress").Should().NotBeEmpty();
    }

    [Fact]
    public void Container_IsA_LabelledRegion()
    {
        var cut = Render<TmToastContainer>();

        var region = cut.Find(".tm-toast-container");
        region.GetAttribute("role").Should().Be("region");
        region.GetAttribute("aria-label").Should().Be("Notifications");
    }

    [Fact]
    public void Container_TwoPersistentLiveRegions_ExistEmpty_OnFirstRender()
    {
        var cut = Render<TmToastContainer>();

        var polite = cut.Find("[data-toast-live='polite']");
        var assertive = cut.Find("[data-toast-live='assertive']");
        polite.GetAttribute("role").Should().Be("status");
        assertive.GetAttribute("role").Should().Be("alert");
        polite.TextContent.Should().BeEmpty("nothing was announced yet");
        assertive.TextContent.Should().BeEmpty("nothing was announced yet");
    }

    [Fact]
    public void Container_Show_AnnouncesTitleAndMessage_InThePoliteRegion()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowInfo("Saved", "Backup");
        cut.Render();

        cut.WaitForAssertion(() =>
            cut.Find("[data-toast-live='polite']").TextContent.Trim().Should().Be("Backup: Saved"));
    }

    // Plan 4ce1b994 (TOP-LAYER-PIN §4.2): while a native modal <dialog> is open the registry defers
    // the container's first show, so the announcement happened in a display:none container and was
    // never spoken. When the deferred show lands, tm-toast.js calls OnPinShown: every toast still
    // visible is announced again — in the region of its own politeness.
    [Fact]
    public async Task Container_OnPinShown_ReAnnouncesTheVisibleToasts()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();
        svc.ShowInfo("Saved", "Backup");
        svc.ShowError("Failed");
        cut.Render();
        // Each push announces only its NEW text, so after the error push the polite region is empty:
        // the precondition the re-announce has to repair.
        cut.WaitForAssertion(() =>
        {
            cut.Find("[data-toast-live='assertive']").TextContent.Trim().Should().Be("Failed");
            cut.Find("[data-toast-live='polite']").TextContent.Trim().Should().BeEmpty();
        });

        await cut.InvokeAsync(() => cut.Instance.OnPinShown());

        cut.WaitForAssertion(() =>
        {
            cut.Find("[data-toast-live='polite']").TextContent.Trim().Should().Be("Backup: Saved");
            cut.Find("[data-toast-live='assertive']").TextContent.Trim().Should().Be("Failed");
        });
    }

    [Fact]
    public async Task Container_OnPinShown_WithoutToasts_AnnouncesNothing()
    {
        var cut = Render<TmToastContainer>();

        await cut.InvokeAsync(() => cut.Instance.OnPinShown());

        cut.Find("[data-toast-live='polite']").TextContent.Trim().Should().BeEmpty();
        cut.Find("[data-toast-live='assertive']").TextContent.Trim().Should().BeEmpty();
    }

    // ── 2.17 TestId hook (BF-2.17-UPSTREAM-API §8) ──

    [Fact]
    public void Container_TestId_LandsOnCardRootAndMessage_NotOnLiveRegions()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.Show(new ToastOptions
        {
            Message = "Saved with a test id",
            TestId = "save-toast",
            Duration = 0,
        });
        cut.Render();

        var card = cut.Find(".tm-toast");
        card.GetAttribute("data-testid").Should().Be("save-toast",
            "ToastOptions.TestId lands on the visible .tm-toast card root");
        var message = cut.Find(".tm-toast-message");
        message.GetAttribute("data-testid").Should().Be("save-toast-message",
            "the visible .tm-toast-message is namespaced as {TestId}-message");
        message.TextContent.Trim().Should().Be("Saved with a test id");

        cut.FindAll("[data-testid='save-toast']").Should().HaveCount(1);
        cut.FindAll("[data-testid='save-toast-message']").Should().HaveCount(1,
            "the recommended Playwright locator page.getByTestId(testId + \"-message\") is unique");

        cut.Find("[data-toast-live='polite']").GetAttribute("data-testid")
            .Should().BeNull("live regions stay untagged — 2.16 persistent live region is unchanged");
        cut.Find("[data-toast-live='assertive']").GetAttribute("data-testid")
            .Should().BeNull();
    }

    [Fact]
    public void Container_TestId_MessageTextIsDuplicatedInTheLiveRegion_ByDesign()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.Show(new ToastOptions
        {
            Message = "Saved with a test id",
            TestId = "save-toast",
            Duration = 0,
        });
        cut.Render();

        cut.WaitForAssertion(() =>
            cut.Find("[data-toast-live='polite']").TextContent.Trim()
                .Should().Be("Saved with a test id"));

        cut.FindAll("div").Count(n => n.TextContent.Trim() == "Saved with a test id")
            .Should().BeGreaterThanOrEqualTo(2,
                "getByText matches the card AND the sr-only live region — use data-testid, not getByText");
        cut.Find(".tm-toast-message").TextContent.Trim().Should().Be("Saved with a test id");
        cut.Find("[data-toast-live='polite']").TextContent.Trim().Should().Be("Saved with a test id");
    }

    [Fact]
    public void Container_WithoutTestId_EmitsNoDataTestIdOnCardOrMessage()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowInfo("FYI");
        cut.Render();

        cut.Find(".tm-toast").GetAttribute("data-testid").Should().BeNull();
        cut.Find(".tm-toast-message").GetAttribute("data-testid").Should().BeNull();
    }

    [Fact]
    public void Container_Error_AnnouncesInTheAssertiveRegion()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowError("Failed");
        cut.Render();

        cut.WaitForAssertion(() =>
            cut.Find("[data-toast-live='assertive']").TextContent.Trim().Should().Be("Failed"));
    }

    [Fact]
    public void Container_Dedupe_AnnouncesOncePerTextChange()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.Show(new ToastOptions { Message = "Saving…", Key = "save" });
        cut.Render();
        cut.WaitForAssertion(() =>
            cut.Find("[data-toast-live='polite']").TextContent.Trim().Should().Be("Saving…"));

        // Same text: the replacement announces NOTHING (an unchanged textContent would not be
        // re-spoken by a screen reader anyway).
        svc.Show(new ToastOptions { Message = "Saving…", Key = "save" });
        cut.Render();
        cut.WaitForAssertion(() => cut.Find(".tm-toast-message").TextContent.Trim().Should().Be("Saving…"));
        cut.Find("[data-toast-live='polite']").TextContent.Trim().Should().Be("Saving…");

        // Changed text: exactly one fresh announcement of the new text.
        svc.Show(new ToastOptions { Message = "Saved", Key = "save" });
        cut.Render();
        cut.WaitForAssertion(() =>
            cut.Find("[data-toast-live='polite']").TextContent.Trim().Should().Be("Saved"));
    }

    [Fact]
    public void Container_ToastCard_CarriesNoLiveRole()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowInfo("FYI");
        svc.ShowError("Boom");
        cut.Render();

        foreach (var card in cut.FindAll(".tm-toast"))
            card.HasAttribute("role").Should().BeFalse("announcements live in the two persistent regions, not the cards");
    }

    // ── F3 review round 3 (V1b): the container re-raises on every push ─────────
    // The round-2 raise was keyed on the VISIBLE COUNT: a push at the MaxVisible cap (count
    // unchanged) or an expire+push in one render never re-raised, so the newest toast painted
    // UNDER a sheet or dialog opened after the first push. The container must track the newest
    // toast id instead and raise whenever an unseen id appears.

    [Fact]
    public void Container_Raises_OnEveryPush_EvenAtTheMaxVisibleCap()
    {
        var module = JSInterop.SetupModule("./_content/Tempo.Blazor/js/tm-top-layer.js");
        module.SetupVoid("pinRoot", _ => true).SetVoidResult();
        module.SetupVoid("raise", _ => true).SetVoidResult();

        var cut = Render<TmToastContainer>(p => p.Add(c => c.MaxVisible, 1));
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowSuccess("One");
        cut.Render();
        svc.ShowSuccess("Two");
        cut.Render();

        // MaxVisible=1: the visible count stays 1 across both pushes, yet each push must re-raise
        // the container above every surface promoted in between.
        module.Invocations.Where(i => i.Identifier == "raise").Should().HaveCount(2,
            "a push at the MaxVisible cap changes no count — only the newest-id tracking re-raises");
    }

    [Fact]
    public void Container_Raises_WhenAVisibleToastExpiresAndAnotherPushesInOneRender()
    {
        var module = JSInterop.SetupModule("./_content/Tempo.Blazor/js/tm-top-layer.js");
        module.SetupVoid("pinRoot", _ => true).SetVoidResult();
        module.SetupVoid("raise", _ => true).SetVoidResult();

        var cut = Render<TmToastContainer>(p => p.Add(c => c.MaxVisible, 2));
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowSuccess("One");
        cut.Render();
        svc.ShowSuccess("Two");
        cut.Render();

        // Expire the OLDEST and push a new one before a render runs: the count is unchanged (still
        // 2 of MaxVisible 2) but the newest id changed, so the container must re-raise.
        svc.Remove(svc.Toasts.OrderBy(t => t.CreatedAt).First().Id);
        svc.ShowInfo("Three");
        cut.Render();

        module.Invocations.Where(i => i.Identifier == "raise").Should().HaveCount(3,
            "an expire+push in one render changes no count — the newest-id tracking must still re-raise");
    }

    [Fact]
    public void Container_Demotes_WhenTheLastToastLeaves_AndUnpins()
    {
        var module = JSInterop.SetupModule("./_content/Tempo.Blazor/js/tm-top-layer.js");
        module.SetupVoid("pinRoot", _ => true).SetVoidResult();
        module.SetupVoid("unpinRoot", _ => true).SetVoidResult();
        module.SetupVoid("raise", _ => true).SetVoidResult();
        module.SetupVoid("demote", _ => true).SetVoidResult();

        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowSuccess("One");
        cut.Render();
        svc.Remove(svc.Toasts.Single().Id);
        cut.Render();

        module.Invocations.Where(i => i.Identifier == "demote").Should().HaveCount(1,
            "the persistent container demotes when the last toast leaves");
        module.Invocations.Where(i => i.Identifier == "unpinRoot").Should().HaveCount(1,
            "a demoted container leaves the pinned-on-top registry so promote() stops re-raising it");
    }

    // ── F6 follow-up (c51ddf81 #4): a dismissed toast must not strand focus on <body> ──────
    // The container is inert-exempt status UI, so its dismiss button can hold focus while a
    // modal sheet/dialog is open. Removing the toast removes that button, so the container asks
    // the shared focus trap to recover the lost focus — once per render in which an id leaves
    // the visible set, and never on a push.

    [Fact]
    public void Container_PushingAToast_DoesNotAskTheTrapToRecoverFocus()
    {
        var trap = JSInterop.SetupModule("./_content/Tempo.Blazor/js/tm-focus-trap.js");
        trap.Setup<bool>("restoreTrapFocusIfLost", _ => true).SetResult(true);

        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowSuccess("One");
        cut.WaitForAssertion(() => cut.FindAll(".tm-toast").Should().HaveCount(1));

        trap.Invocations.Where(i => i.Identifier == "restoreTrapFocusIfLost").Should().BeEmpty(
            "a push never moves focus and must not ask the trap for anything");
    }

    [Fact]
    public void Container_RemovingAToast_AsksTheTrapToRecoverLostFocus()
    {
        var trap = JSInterop.SetupModule("./_content/Tempo.Blazor/js/tm-focus-trap.js");
        trap.Setup<bool>("restoreTrapFocusIfLost", _ => true).SetResult(true);

        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowSuccess("One");
        cut.WaitForAssertion(() => cut.FindAll(".tm-toast").Should().HaveCount(1));

        svc.Remove(svc.Toasts.Single().Id);
        cut.WaitForAssertion(() => cut.FindAll(".tm-toast").Should().BeEmpty());

        trap.Invocations.Where(i => i.Identifier == "restoreTrapFocusIfLost").Should().HaveCount(1,
            "the removed toast took its focused dismiss button along — the trap gets one chance to recover");
    }

    [Fact]
    public void Container_MaxVisible1_ReplacingTheVisibleToast_AsksTheTrapToRecoverLostFocus()
    {
        // Review fix: the ask keyed on the visible COUNT misses replacements — at MaxVisible=1 the
        // second push replaces the rendered card and the count stays 1, yet the toast that could
        // hold focus left the DOM. The visible id set drops an entry: exactly one ask.
        var trap = JSInterop.SetupModule("./_content/Tempo.Blazor/js/tm-focus-trap.js");
        trap.Setup<bool>("restoreTrapFocusIfLost", _ => true).SetResult(true);

        var cut = Render<TmToastContainer>(p => p.Add(c => c.MaxVisible, 1));
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowSuccess("One");
        cut.WaitForAssertion(() => cut.FindAll(".tm-toast").Should().HaveCount(1));
        trap.Invocations.Where(i => i.Identifier == "restoreTrapFocusIfLost").Should().BeEmpty();

        svc.ShowInfo("Two");
        cut.WaitForAssertion(() => cut.Find(".tm-toast-message").TextContent.Trim().Should().Be("Two"));

        trap.Invocations.Where(i => i.Identifier == "restoreTrapFocusIfLost").Should().HaveCount(1,
            "the replaced card left the DOM — a count comparison never sees this, the id set does");
    }

    [Fact]
    public void Container_MaxVisible1_PushTwoAndRemoveTheVisibleToast_AsksTheTrapToRecoverExactlyOnce()
    {
        // Review fix: "push 2, remove visible → exactly one invocation". The second push and the
        // removal of the rendered card coalesce into one render: the visible id set moves
        // {first} -> {second} in a single pass — one ask for the whole exchange, never two, and
        // a count comparison would ask ZERO times (1 -> 1 -> 1, never "dropped").
        var trap = JSInterop.SetupModule("./_content/Tempo.Blazor/js/tm-focus-trap.js");
        trap.Setup<bool>("restoreTrapFocusIfLost", _ => true).SetResult(true);

        var cut = Render<TmToastContainer>(p => p.Add(c => c.MaxVisible, 1));
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowSuccess("One");
        cut.WaitForAssertion(() => cut.FindAll(".tm-toast").Should().HaveCount(1));
        trap.Invocations.Where(i => i.Identifier == "restoreTrapFocusIfLost").Should().BeEmpty();

        var renderedId = svc.Toasts.Single(t => t.Message == "One").Id;
        svc.ShowInfo("Two");
        svc.Remove(renderedId);
        cut.WaitForAssertion(() => cut.Find(".tm-toast-message").TextContent.Trim().Should().Be("Two"));

        trap.Invocations.Where(i => i.Identifier == "restoreTrapFocusIfLost").Should().HaveCount(1,
            "one coalesced id-set change ({first} -> {second}) asks the trap exactly once");
    }

    // ── fze-3: action button, Content fragment, pause on hover/focus, Escape, politeness ──

    [Fact]
    public void Container_RendersActionButton_ClickInvokesDelegateAndClosesToast()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();
        var invoked = false;
        svc.Show(new ToastOptions
        {
            Message = "Deleted",
            Action = new ToastAction { Label = "Restore", OnClick = () => { invoked = true; return Task.CompletedTask; } },
        });
        cut.Render();

        var button = cut.Find(".tm-toast-action");
        button.TextContent.Trim().Should().Be("Restore");

        button.Click();
        cut.Render();

        invoked.Should().BeTrue("activating the action runs the delegate");
        cut.FindAll(".tm-toast").Should().BeEmpty("the toast closes after its action ran");
    }

    [Fact]
    public void Container_ShowUndo_RendersLocalizedUndoLabel()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowUndo("Item deleted", () => Task.CompletedTask);
        cut.Render();

        cut.Find(".tm-toast-action").TextContent.Trim().Should().Be("Undo");
    }

    [Fact]
    public void Container_RendersContentFragmentBelowMessage()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.Show(new ToastOptions
        {
            Message = "Body",
            Content = builder => builder.AddMarkupContent(0, "<em>extra</em>"),
        });
        cut.Render();

        cut.Find(".tm-toast-custom").TextContent.Should().Contain("extra");
    }

    [Fact]
    public void Container_PoliteToast_IsAnnouncedViaThePoliteRegion()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowInfo("FYI");
        cut.Render();

        cut.WaitForAssertion(() =>
            cut.Find("[data-toast-live='polite']").TextContent.Trim().Should().Be("FYI"));
    }

    [Fact]
    public void Container_MouseEnter_PausesAndMarksPaused_MouseLeave_Resumes()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowInfo("hover me");
        cut.Render();
        var id = svc.Toasts[0].Id;

        cut.Find(".tm-toast").TriggerEvent("onmouseenter", new MouseEventArgs());
        cut.Render();

        svc.IsPaused(id).Should().BeTrue("hovering pauses the auto-dismiss timer");
        cut.Find(".tm-toast").ClassList.Should().Contain("tm-toast--paused",
            "the paused modifier freezes the progress animation via animation-play-state");

        cut.Find(".tm-toast").TriggerEvent("onmouseleave", new MouseEventArgs());
        cut.Render();

        svc.IsPaused(id).Should().BeFalse("leaving resumes the timer with the remaining time");
        cut.Find(".tm-toast").ClassList.Should().NotContain("tm-toast--paused");
    }

    [Fact]
    public void Container_FocusIn_Pauses_FocusOut_Resumes()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowInfo("focus me");
        cut.Render();
        var id = svc.Toasts[0].Id;

        cut.Find(".tm-toast").TriggerEvent("onfocusin", new FocusEventArgs());
        cut.Render();
        svc.IsPaused(id).Should().BeTrue("focusing into the toast (Tab to its buttons) pauses it");

        cut.Find(".tm-toast").TriggerEvent("onfocusout", new FocusEventArgs());
        cut.Render();
        svc.IsPaused(id).Should().BeFalse();
    }

    [Fact]
    public void Container_PauseOnHoverFalse_DoesNotPause()
    {
        var cut = Render<TmToastContainer>(p => p.Add(c => c.PauseOnHover, false));
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowInfo("never pause");
        cut.Render();
        var id = svc.Toasts[0].Id;

        cut.Find(".tm-toast").TriggerEvent("onmouseenter", new MouseEventArgs());
        cut.Render();

        svc.IsPaused(id).Should().BeFalse();
        cut.Find(".tm-toast").ClassList.Should().NotContain("tm-toast--paused");
    }

    [Fact]
    public void Container_StickyToast_DoesNotPauseOnHover()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowInfo("sticky", duration: 0);
        cut.Render();
        var id = svc.Toasts[0].Id;

        cut.Find(".tm-toast").TriggerEvent("onmouseenter", new MouseEventArgs());
        cut.Render();

        svc.IsPaused(id).Should().BeFalse("a sticky toast has no timer to pause");
    }

    [Fact]
    public void Container_EscapeDismissal_ComesFromTheJsModule_DismissToastRemovesTheCard()
    {
        // Escape handling lives in tm-toast.js (keydown listener on the container): Blazor only
        // exposes the dismissal entry point the module calls.
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowInfo("escapable");
        cut.Render();
        cut.FindAll(".tm-toast").Should().HaveCount(1);

        cut.Instance.DismissToast(svc.Toasts.Single().Id);
        cut.Render();

        cut.FindAll(".tm-toast").Should().BeEmpty("DismissToast (fired by the JS Escape listener) removes the card");
    }

    [Fact]
    public void Container_ActionButton_CarriesTheAltTKeyshortcut()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowUndo("Item deleted", () => Task.CompletedTask);
        cut.Render();

        cut.Find(".tm-toast-action").GetAttribute("aria-keyshortcuts").Should().Be("Alt+T",
            "the JS module focuses the newest action button on Alt+T and the button advertises it");
    }

    [Fact]
    public void Container_DoubleClickAction_RunsTheDelegateOnce()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();
        var invocations = 0;
        svc.Show(new ToastOptions
        {
            Message = "Deleted",
            Action = new ToastAction { Label = "Restore", OnClick = () => { invocations++; return Task.CompletedTask; } },
        });
        cut.Render();

        cut.Find(".tm-toast-action").Click();
        cut.Render();

        invocations.Should().Be(1);
        cut.FindAll(".tm-toast-action").Should().BeEmpty(
            "the toast is removed BEFORE the delegate runs — a second click lands on a gone card");
        cut.FindAll(".tm-toast").Should().BeEmpty();
    }

    [Fact]
    public void Container_ActionDelegateThrowing_StillClosesTheToast()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();
        svc.Show(new ToastOptions
        {
            Message = "Deleted",
            Action = new ToastAction { Label = "Restore", OnClick = () => throw new InvalidOperationException("boom") },
        });
        cut.Render();

        var click = () => cut.Find(".tm-toast-action").Click();

        click.Should().Throw<InvalidOperationException>();
        cut.Render();
        cut.FindAll(".tm-toast").Should().BeEmpty("remove-first means the toast closes even when the delegate throws");
    }

    [Fact]
    public void Container_MinActionDuration_FloorsActionToasts()
    {
        var cut = Render<TmToastContainer>(p => p.Add(c => c.MinActionDuration, 15000));
        var svc = Services.GetRequiredService<ToastService>();

        svc.Show(new ToastOptions { Message = "m", Duration = 3000, Action = new ToastAction { Label = "Undo" } });
        cut.Render();

        svc.Toasts[0].Duration.Should().Be(15000, "the container pushes its floor into the service");
        cut.Find(".tm-toast-progress-bar").GetAttribute("style").Should().Contain("15000ms");
    }

    [Fact]
    public void Container_MinActionDuration_DefaultIsTenSeconds()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.Show(new ToastOptions { Message = "m", Duration = 3000, Action = new ToastAction { Label = "Undo" } });
        cut.Render();

        svc.Toasts[0].Duration.Should().Be(10_000);
    }

    [Fact]
    public async Task Container_DocumentHidden_PausesAll_VisibleResumesNonHeldToasts()
    {
        var module = JSInterop.SetupModule("./_content/Tempo.Blazor/js/tm-toast-visibility.js");
        module.Setup<bool>("watch", _ => true).SetResult(false);

        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();
        svc.ShowInfo("one");
        svc.ShowInfo("two");
        cut.Render();
        var idOne = svc.Toasts[0].Id;

        var instance = cut.Instance;
        await instance.OnDocumentVisibilityChanged(hidden: true);
        cut.Render();

        svc.IsPaused(idOne).Should().BeTrue("a hidden document pauses every auto-dismiss timer");

        // A toast the user is hovering when the tab hides must stay paused after the tab returns.
        cut.FindAll(".tm-toast")[0].TriggerEvent("onmouseenter", new MouseEventArgs());
        cut.Render();

        await instance.OnDocumentVisibilityChanged(hidden: false);
        cut.Render();

        svc.IsPaused(idOne).Should().BeTrue("the hovered toast stays paused — the hold outlives the tab switch");
        svc.Toasts.Count(t => !svc.IsPaused(t.Id)).Should().Be(1, "the non-held toast resumed");
    }

    // ── fze-4: loading spinner, Warning politeness, deck, center positions ──

    [Fact]
    public void Container_LoadingToast_RendersSpinner_AndNoProgressBar()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.Show(new ToastOptions { Message = "Loading", IsLoading = true });
        cut.Render();

        cut.Find(".tm-toast").ClassList.Should().Contain("tm-toast--loading");
        cut.Find(".tm-toast-spinner").GetAttribute("aria-hidden").Should().Be("true",
            "the spinner is decorative — the live region announces the message");
        cut.FindAll(".tm-toast-progress").Should().BeEmpty("a loading toast has no countdown to show");
    }

    [Fact]
    public void Container_NonLoadingToast_RendersNoSpinner()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowInfo("plain");
        cut.Render();

        cut.FindAll(".tm-toast-spinner").Should().BeEmpty();
        cut.FindAll(".tm-toast-icon").Should().NotBeEmpty("the severity icon is the non-loading visual");
    }

    [Fact]
    public void Container_Warning_AnnouncesInTheAssertiveRegion_ByDefault()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowWarning("Careful");
        cut.Render();

        cut.WaitForAssertion(() =>
            cut.Find("[data-toast-live='assertive']").TextContent.Trim().Should().Be("Careful"));
        cut.Find("[data-toast-live='polite']").TextContent.Trim().Should().BeEmpty();
    }

    [Fact]
    public void Container_Warning_WithExplicitPoliteness_Polite_IsAnnouncedInThePoliteRegion()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.Show(new ToastOptions { Message = "Careful", Severity = ToastSeverity.Warning, Politeness = ToastPoliteness.Polite });
        cut.Render();

        cut.WaitForAssertion(() =>
            cut.Find("[data-toast-live='polite']").TextContent.Trim().Should().Be("Careful"));
        cut.Find("[data-toast-live='assertive']").TextContent.Trim().Should().BeEmpty();
    }

    [Fact]
    public void Container_Stacked_RendersTheDeckModifier()
    {
        var cut = Render<TmToastContainer>(p => p.Add(c => c.Stacked, true));
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowInfo("one");
        svc.ShowInfo("two");
        svc.ShowInfo("three");
        svc.ShowInfo("four");
        cut.Render();

        cut.Find(".tm-toast-container").ClassList.Should().Contain("tm-toast-container--stacked",
            "Stacked=true switches the container into the collapsed-deck presentation");
        var cards = cut.FindAll(".tm-toast");
        cards.Should().HaveCount(4, "the deck keeps every toast in the DOM — CSS collapses the layers");
        cards[0].ClassList.Should().Contain("tm-toast--deck-collapsed",
            "only the newest three layers stay fully visible — the oldest card collapses to a strip");
        cards[1].ClassList.Should().NotContain("tm-toast--deck-collapsed");
        cards[2].ClassList.Should().NotContain("tm-toast--deck-collapsed");
        cards[3].ClassList.Should().NotContain("tm-toast--deck-collapsed");
    }

    [Fact]
    public async Task Container_HoveringALoadingToast_RePausesIt_WhenThePromiseSettles()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        var gate = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var pending = svc.PromiseAsync(_ => gate.Task,
            new ToastPromiseOptions { LoadingMessage = "Working…", SuccessMessage = r => $"Got {r}" });
        cut.Render();
        var id = svc.Toasts.Should().ContainSingle().Which.Id;

        // Hover while the toast is still LOADING: a loading toast is sticky (duration 0), so there
        // is no timer to pause yet — but the hold must register, and the moment the promise settles
        // (the update gives the toast a real duration and arms the timer) the hold re-pauses it.
        cut.Find(".tm-toast").TriggerEvent("onmouseenter", new MouseEventArgs());
        cut.Render();
        svc.IsPaused(id).Should().BeFalse("a sticky loading toast has no timer to pause");

        gate.SetResult(7);
        await pending;
        cut.Render();

        svc.IsPaused(id).Should().BeTrue(
            "the held toast is re-paused when the settle arms its auto-dismiss timer");
        cut.Find(".tm-toast").ClassList.Should().Contain("tm-toast--paused");
    }

    [Fact]
    public void Container_Stacked_RendersTheHiddenCount_AsANonLiveSrOnlyText()
    {
        var cut = Render<TmToastContainer>(p => p.Add(c => c.Stacked, true));
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowInfo("one");
        svc.ShowInfo("two");
        svc.ShowInfo("three");
        cut.Render();
        cut.FindAll("[data-toast-deck-count]").Should().BeEmpty(
            "with no collapsed card there is nothing to count");

        svc.ShowInfo("four");
        svc.ShowInfo("five");
        cut.Render();

        var count = cut.FindAll("[data-toast-deck-count]").Should().ContainSingle().Subject;
        count.ClassList.Should().Contain("tm-sr-only");
        count.TextContent.Trim().Should().Be("2 hidden notifications",
            "the two collapsed strips are counted for screen readers");
        count.GetAttribute("role").Should().BeNull("the count is NOT a live region — the live regions announce toasts");
        count.GetAttribute("aria-live").Should().BeNull();
    }

    [Fact]
    public void Container_NotStacked_RendersNoDeckClasses()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        svc.ShowInfo("one");
        svc.ShowInfo("two");
        svc.ShowInfo("three");
        svc.ShowInfo("four");
        cut.Render();

        cut.Find(".tm-toast-container").ClassList.Should().NotContain("tm-toast-container--stacked");
        cut.FindAll(".tm-toast--deck-collapsed").Should().BeEmpty(
            "without Stacked no card collapses, however many are visible");
    }

    [Fact]
    public void Container_PositionClass_TopCenter()
    {
        var cut = Render<TmToastContainer>(p => p.Add(c => c.Position, ToastPosition.TopCenter));

        cut.Find(".tm-toast-container").ClassList.Should().Contain("tm-toast-container--top-center");
    }

    [Fact]
    public void Container_PositionClass_BottomCenter()
    {
        var cut = Render<TmToastContainer>(p => p.Add(c => c.Position, ToastPosition.BottomCenter));

        cut.Find(".tm-toast-container").ClassList.Should().Contain("tm-toast-container--bottom-center");
    }

    [Fact]
    public async Task Container_PromiseFlow_UpdatesTheLoadingToastInPlace()
    {
        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();

        // Gated so the loading phase is actually observable: an already-completed task would skip
        // straight to the success update before the first render.
        var gate = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var pending = svc.PromiseAsync(_ => gate.Task,
            new ToastPromiseOptions { LoadingMessage = "Working…", SuccessMessage = r => $"Got {r}" });
        cut.Render();

        cut.WaitForAssertion(() => cut.Find(".tm-toast-spinner").Should().NotBeNull());
        cut.Find(".tm-toast-message").TextContent.Trim().Should().Be("Working…");
        cut.FindAll(".tm-toast-progress").Should().BeEmpty();

        gate.SetResult(7);
        await pending;
        cut.Render();

        cut.WaitForAssertion(() => cut.Find(".tm-toast-message").TextContent.Trim().Should().Be("Got 7"));
        cut.FindAll(".tm-toast").Should().HaveCount(1, "the success renders in the SAME card");
        cut.FindAll(".tm-toast-spinner").Should().BeEmpty("the spinner is gone after the promise settled");
        cut.Find(".tm-toast").ClassList.Should().Contain("tm-toast--success");
    }

    // ── 2.11.1: OnAfterRenderAsync is re-entrant — dismissing the last toast must not end the circuit ──
    // The dismiss click removes the last card; the demote branch of OnAfterRenderAsync awaits the
    // module's unwatch(). The removed card's focusout/mouseleave (and the announce clear/refill)
    // render the container AGAIN while that await is pending, and the second OnAfterRenderAsync
    // used to walk the same teardown over the same fields: the first continuation then
    // dereferenced a module field the second had already nulled (NullReferenceException on a
    // Blazor Server circuit, measured 6/6 in an application e2e).

    [Fact]
    public async Task Container_DismissingTheLastToast_WhileUnwatchIsInFlight_DoesNotThrow_AndRecovers()
    {
        var visibility = JSInterop.SetupModule("./_content/Tempo.Blazor/js/tm-toast-visibility.js");
        visibility.Setup<bool>("watch", _ => true).SetResult(false);
        // No result: every unwatch() stays pending until the test completes it, which is the
        // interleaving a real circuit produces (a JS round trip between the two renders).
        var unwatch = visibility.SetupVoid("unwatch", _ => true);
        var toastJs = JSInterop.SetupModule("./_content/Tempo.Blazor/js/tm-toast.js");
        toastJs.SetupVoid("attach", _ => true).SetVoidResult();
        var detach = toastJs.SetupVoid("detach", _ => true);
        var swipe = JSInterop.SetupModule("./_content/Tempo.Blazor/js/tm-toast-swipe.js");
        swipe.SetupVoid("attachSwipe", _ => true).SetVoidResult();
        var detachSwipe = swipe.SetupVoid("detachSwipe", _ => true);

        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();
        svc.ShowSuccess("Bye");
        cut.Render();
        cut.WaitForAssertion(() => visibility.Invocations.Count(i => i.Identifier == "watch").Should().Be(1));

        // The dismiss click: the last card leaves, the demote branch parks on the pending unwatch.
        cut.Find(".tm-toast-dismiss").Click();
        cut.WaitForAssertion(() => cut.FindAll(".tm-toast").Should().BeEmpty());
        cut.WaitForAssertion(() => visibility.Invocations.Count(i => i.Identifier == "unwatch").Should().BeGreaterThan(0));

        // Re-render while the first teardown is still parked (what the removed card's
        // focusout / mouseleave do on a real circuit).
        await cut.InvokeAsync(() => { });
        cut.Render();
        cut.Render();

        // The JS round trips complete in the order they were issued; with the defect the second
        // teardown walks the same fields and the first continuation dereferences a null module.
        unwatch.SetVoidResult();
        detach.SetVoidResult();
        detachSwipe.SetVoidResult();
        await cut.InvokeAsync(() => { });
        cut.Render();

        // The container must still work: a new toast watches again and the card renders.
        svc.ShowInfo("Again");
        cut.Render();
        cut.WaitForAssertion(() =>
        {
            cut.FindAll(".tm-toast").Should().HaveCount(1);
            visibility.Invocations.Count(i => i.Identifier == "watch").Should().Be(2,
                "a container that tore down cleanly watches again for the next toast");
        });
    }

    /// <summary>The three toast modules, every call answered at once except <c>watch</c>, which stays pending.</summary>
    private (BunitJSModuleInterop Visibility, JSRuntimeInvocationHandler<bool> Watch, BunitJSModuleInterop Toast, BunitJSModuleInterop Swipe)
        SetupToastModulesWithPendingWatch()
    {
        var visibility = JSInterop.SetupModule("./_content/Tempo.Blazor/js/tm-toast-visibility.js");
        var watch = visibility.Setup<bool>("watch", _ => true);   // pending until the test completes it
        visibility.SetupVoid("unwatch", _ => true).SetVoidResult();
        var toast = JSInterop.SetupModule("./_content/Tempo.Blazor/js/tm-toast.js");
        toast.SetupVoid("attach", _ => true).SetVoidResult();
        toast.SetupVoid("detach", _ => true).SetVoidResult();
        var swipe = JSInterop.SetupModule("./_content/Tempo.Blazor/js/tm-toast-swipe.js");
        swipe.SetupVoid("attachSwipe", _ => true).SetVoidResult();
        swipe.SetupVoid("detachSwipe", _ => true).SetVoidResult();
        return (visibility, watch, toast, swipe);
    }

    [Fact]
    public void Container_RenderWhileWatchIsPending_DoesNotIssueASecondWatch()
    {
        // Single-flight, measured at the call: a second toast renders the container again while the
        // first pass is parked on watch(). Without the guard that second pass sees
        // _watchingVisibility still false and issues a SECOND watch for the same handle.
        var (visibility, watch, _, _) = SetupToastModulesWithPendingWatch();

        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();
        svc.ShowSuccess("One");
        cut.Render();
        visibility.Invocations.Count(i => i.Identifier == "watch").Should().Be(1);

        svc.ShowInfo("Two");
        cut.Render();
        visibility.Invocations.Count(i => i.Identifier == "watch").Should().Be(1,
            "single-flight: a render while watch() is pending must not issue a second watch");

        watch.SetResult(false);
        cut.WaitForAssertion(() => cut.FindAll(".tm-toast").Should().HaveCount(2));
    }

    [Fact]
    public void Container_DismissingTheToast_WhileWatchIsInFlight_UnwatchesAfterWatchReturned()
    {
        // The other half of the same re-entrancy: the toast leaves while the FIRST pass is still
        // parked on watch(). Single-flight serves the second render by a re-run AFTER watch()
        // returned; that re-run sees the final state (no toast) and unwatches exactly once.
        // What this test measures: the unwatch count and the absence of an exception from the
        // parked pass. Without the guard (the locals alone) the second pass runs at once, finds
        // _watchingVisibility still false, issues no unwatch and disposes the module under the
        // pending watch; bUnit then faults that watch (the red reason measured by mutation).
        var (visibility, watch, _, _) = SetupToastModulesWithPendingWatch();

        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();
        svc.ShowSuccess("Bye");
        cut.Render();
        visibility.Invocations.Count(i => i.Identifier == "watch").Should().Be(1);

        svc.Remove(svc.Toasts.Single().Id);   // the last toast leaves while watch() is still pending
        cut.Render();
        cut.FindAll(".tm-toast").Should().BeEmpty();
        visibility.Invocations.Count(i => i.Identifier == "unwatch").Should().Be(0,
            "the demote pass is deferred until watch() returned");

        watch.SetResult(false);

        cut.WaitForAssertion(() => visibility.Invocations.Count(i => i.Identifier == "unwatch").Should().Be(1,
            "a toast-less container must not keep a visibility watcher registered"));
    }

    [Fact]
    public async Task Container_DisposedWhileWatchIsPending_AttachesNothingWhenWatchResolves()
    {
        // Dispose racing a PARKED pass: the pass is awaiting watch() when the component is torn
        // down. When watch() resolves afterwards the pass must stop: no import of tm-toast.js /
        // tm-toast-swipe.js, no attach, no attachSwipe, and the watcher flag is not set for a
        // module DisposeAsync already released. NOT covered here: DisposeAsync racing a pass that
        // is parked in the demote branch (detach/detachSwipe pending) or in pin/raise.
        var (visibility, watch, toast, swipe) = SetupToastModulesWithPendingWatch();

        var cut = Render<TmToastContainer>();
        var svc = Services.GetRequiredService<ToastService>();
        svc.ShowSuccess("One");
        cut.Render();
        visibility.Invocations.Count(i => i.Identifier == "watch").Should().Be(1);

        await cut.Instance.DisposeAsync();
        watch.SetResult(false);
        await Task.Delay(100);   // let the parked pass resume; there is nothing to wait FOR

        JSInterop.Invocations.Where(i => i.Identifier == "import"
                && i.Arguments.OfType<string>().Any(a => a.EndsWith("/tm-toast.js") || a.EndsWith("/tm-toast-swipe.js")))
            .Should().BeEmpty("a pass that resumed after DisposeAsync must not import further modules");
        toast.Invocations.Where(i => i.Identifier == "attach").Should().BeEmpty();
        swipe.Invocations.Where(i => i.Identifier == "attachSwipe").Should().BeEmpty();
    }
}
