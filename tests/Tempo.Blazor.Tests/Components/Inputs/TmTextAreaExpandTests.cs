using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Tempo.Blazor.Components.Feedback;
using Tempo.Blazor.Components.Inputs;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.Inputs;

/// <summary>TmTextArea AllowExpand: the opt-in fullscreen editor (live, no commit/cancel).</summary>
public class TmTextAreaExpandTests : LocalizationTestBase
{
    private const string Expand = "button.tm-textarea__expand";
    private const string Big = "[data-testid='textarea-expanded-field']";

    private IRenderedComponent<TmTextArea> RenderExpandable(Action<ComponentParameterCollectionBuilder<TmTextArea>>? more = null)
        => Render<TmTextArea>(p =>
        {
            p.Add(c => c.AllowExpand, true).Add(c => c.Value, "hello").Add(c => c.Label, "Notes");
            more?.Invoke(p);
        });

    private static Task CloseModalAsync(IRenderedComponent<TmTextArea> cut)
        => cut.InvokeAsync(() => cut.FindComponent<TmModal>().Instance.OnClose.InvokeAsync());

    [Fact]
    public void WithoutAllowExpand_MarkupIsToday_NoButtonNoModalNoClass()
    {
        var cut = Render<TmTextArea>(p => p.Add(c => c.Value, "x").Add(c => c.Label, "L"));

        cut.FindAll(Expand).Should().BeEmpty();
        cut.FindAll(".tm-modal-overlay").Should().BeEmpty();
        cut.Find(".tm-input-wrapper").ClassList.Should().BeEquivalentTo(new[] { "tm-input-wrapper" });
        cut.FindAll(".tm-textarea-field").Should().BeEmpty();
        cut.Find("textarea").Attributes.Select(a => a.Name).Should().NotContain(n => n.StartsWith("blazor:onkeydown"));
    }

    [Fact]
    public void AllowExpand_RendersAnIconButtonWithTheAccessibleContract()
    {
        var cut = RenderExpandable();

        var button = cut.Find(Expand);
        button.GetAttribute("type").Should().Be("button");
        button.GetAttribute("aria-label").Should().Be("Expand");
        button.GetAttribute("title").Should().Be("Expand (Ctrl+Shift+F)");
        button.GetAttribute("aria-keyshortcuts").Should().Be("Control+Shift+F");
        button.GetAttribute("aria-haspopup").Should().Be("dialog");
        button.GetAttribute("aria-expanded").Should().Be("false");
        button.QuerySelector("svg").Should().NotBeNull();
        cut.Find(".tm-input-wrapper").ClassList.Should().Contain("tm-input-wrapper--expandable");
    }

    [Fact]
    public void Disabled_RendersNoButton_AndNoKeydownHandler()
    {
        var cut = RenderExpandable(p => p.Add(c => c.Disabled, true));

        cut.FindAll(Expand).Should().BeEmpty();
        cut.Find("textarea").Attributes.Select(a => a.Name).Should().NotContain(n => n.StartsWith("blazor:onkeydown"));
    }

    [Fact]
    public void Click_OpensAFullscreenModalTitledByTheLabel_WithKeyboardTracking()
    {
        var cut = RenderExpandable();

        cut.Find(Expand).Click();

        var modal = cut.FindComponent<TmModal>().Instance;
        modal.Show.Should().BeTrue();
        modal.Title.Should().Be("Notes");
        modal.MobilePresentation.Should().Be(MobilePresentation.Fullscreen);
        modal.Size.Should().Be(ModalSize.Fullscreen);
        modal.TrackVirtualKeyboard.Should().BeTrue();
        cut.Find(Expand).GetAttribute("aria-expanded").Should().Be("true");
        cut.Find(Big).GetAttribute("id").Should().NotBe(cut.Find("textarea").GetAttribute("id"));
    }

    [Fact]
    public void ExpandedTitle_WinsOverLabel_AndFallbackIsLocalized()
    {
        var titled = RenderExpandable(p => p.Add(c => c.ExpandedTitle, "Edit notes"));
        titled.Find(Expand).Click();
        titled.FindComponent<TmModal>().Instance.Title.Should().Be("Edit notes");

        var bare = Render<TmTextArea>(p => p.Add(c => c.AllowExpand, true));
        bare.Find(Expand).Click();
        bare.FindComponent<TmModal>().Instance.Title.Should().Be("Expanded text field");
    }

    [Fact]
    public void TypingInTheBigTextarea_RaisesValueChangedLive_WithTheSameValue()
    {
        var seen = new List<string>();
        var cut = RenderExpandable(p => p.Add(c => c.ValueChanged, EventCallback.Factory.Create<string>(this, v => seen.Add(v))));
        cut.Find(Expand).Click();

        cut.Find(Big).Input("hello world");
        cut.Find(Big).Input("hello world!");

        seen.Should().Equal("hello world", "hello world!");
    }

    [Fact]
    public void ParentValue_FlowsToBothTextareas()
    {
        var cut = RenderExpandable(p => p.Add(c => c.ValueChanged, EventCallback.Factory.Create<string>(this, _ => { })));
        cut.Find(Expand).Click();

        cut.Render(p => p.Add(c => c.Value, "changed"));

        cut.Find(Big).GetAttribute("value").Should().Be("changed");
        cut.Find("textarea:not([data-testid='textarea-expanded-field'])").GetAttribute("value").Should().Be("changed");
    }

    [Fact]
    public void ReadOnly_OpensTheModal_AndTheBigTextareaIsReadonly_NoValueChanged()
    {
        var raised = 0;
        var cut = RenderExpandable(p => p
            .Add(c => c.ReadOnly, true)
            .Add(c => c.ValueChanged, EventCallback.Factory.Create<string>(this, _ => raised++)));

        cut.Find(Expand).Click();

        cut.Find(Big).HasAttribute("readonly").Should().BeTrue();
        cut.Find(Big).Input("nope");
        raised.Should().Be(0);
    }

    [Fact]
    public void MaxLengthCounter_AndError_AreShownInTheModal()
    {
        var cut = RenderExpandable(p => p.Add(c => c.MaxLength, 50).Add(c => c.Error, "Too risky"));

        cut.Find(Expand).Click();

        var big = cut.Find(Big);
        big.GetAttribute("maxlength").Should().Be("50");
        big.GetAttribute("aria-invalid").Should().Be("true");
        var describedBy = big.GetAttribute("aria-describedby")!.Split(' ');
        var error = cut.Find(".tm-textarea-expand__error");
        error.TextContent.Should().Be("Too risky");
        error.GetAttribute("role").Should().Be("alert");
        describedBy.Should().Contain(error.GetAttribute("id")!);
        var counter = cut.Find(".tm-textarea-expand__counter");
        counter.TextContent.Should().Be("5 / 50");
        describedBy.Should().Contain(counter.GetAttribute("id")!);
    }

    [Fact]
    public void NoMaxLength_RendersNoCounter()
    {
        var cut = RenderExpandable();
        cut.Find(Expand).Click();
        cut.FindAll(".tm-textarea-expand__counter").Should().BeEmpty();
    }

    [Fact]
    public void DoneButton_ClosesTheModal_AndRaisesNoValueChanged()
    {
        var raised = 0;
        var cut = RenderExpandable(p => p.Add(c => c.ValueChanged, EventCallback.Factory.Create<string>(this, _ => raised++)));
        cut.Find(Expand).Click();

        cut.Find("[data-testid='textarea-expand-done']").Click();

        cut.FindAll(".tm-modal-overlay").Should().BeEmpty();
        raised.Should().Be(0);
        cut.Find(Expand).GetAttribute("aria-expanded").Should().Be("false");
    }

    [Fact]
    public async Task Escape_ClosesTheModal()
    {
        var cut = RenderExpandable();
        cut.Find(Expand).Click();

        await cut.InvokeAsync(() => cut.FindComponent<TmFocusScope>().Instance.HandleFocusTrapEscapeAsync());

        cut.FindAll(".tm-modal-overlay").Should().BeEmpty();
    }

    [Fact]
    public async Task CloseButton_ClosesTheModal()
    {
        var cut = RenderExpandable();
        cut.Find(Expand).Click();

        await CloseModalAsync(cut);

        cut.FindAll(".tm-modal-overlay").Should().BeEmpty();
    }

    [Fact]
    public void Controlled_ClickOnlyRaisesExpandedChanged_ModalOpensWhenTheParameterChanges()
    {
        var requested = new List<bool>();
        var cut = RenderExpandable(p => p
            .Add(c => c.Expanded, false)
            .Add(c => c.ExpandedChanged, EventCallback.Factory.Create<bool>(this, v => requested.Add(v))));

        cut.Find(Expand).Click();

        requested.Should().Equal(true);
        cut.FindAll(".tm-modal-overlay").Should().BeEmpty("a controlled host that ignores the request keeps the field closed");

        cut.Render(p => p.Add(c => c.Expanded, true));
        cut.FindComponent<TmModal>().Instance.Show.Should().BeTrue();
    }

    [Fact]
    public async Task Controlled_CloseRaisesExpandedChangedFalse_AndTheHostStaysInCharge()
    {
        var requested = new List<bool>();
        var cut = RenderExpandable(p => p
            .Add(c => c.Expanded, true)
            .Add(c => c.ExpandedChanged, EventCallback.Factory.Create<bool>(this, v => requested.Add(v))));

        await CloseModalAsync(cut);

        requested.Should().Equal(false);
        cut.FindComponent<TmModal>().Instance.Show.Should().BeTrue("the parameter was never assigned inside");
        cut.Render(p => p.Add(c => c.Expanded, false));
        cut.FindAll(".tm-modal-overlay").Should().BeEmpty();
    }

    [Fact]
    public void Uncontrolled_SeedsFromTheParameter_AndKeepsTheUserToggleOnRerender()
    {
        var cut = RenderExpandable(p => p.Add(c => c.Expanded, true));
        cut.FindComponent<TmModal>().Instance.Show.Should().BeTrue();

        cut.Find("[data-testid='textarea-expand-done']").Click();
        cut.FindAll(".tm-modal-overlay").Should().BeEmpty();

        cut.Render(p => p.Add(c => c.Value, "other"));   // same Expanded parameter: no re-seed
        cut.FindAll(".tm-modal-overlay").Should().BeEmpty();

        cut.Render(p => p.Add(c => c.Expanded, false));
        cut.Render(p => p.Add(c => c.Expanded, true));    // a REAL change re-applies
        cut.FindComponent<TmModal>().Instance.Show.Should().BeTrue();
    }

    [Fact]
    public void Open_LazilyImportsTheCaretModule_Once()
    {
        var cut = RenderExpandable();
        cut.Find(Expand).Click();

        JSInterop.Invocations.Count(i => i.Identifier == "import" && i.Arguments.Any(a => a?.ToString()?.Contains("tm-textarea-expand.js") == true))
            .Should().Be(1);
    }

    private const string ModulePath = "./_content/Tempo.Blazor/js/tm-textarea-expand.js";

    private static string InlineRef(IRenderedComponent<TmTextArea> cut)
        => cut.Find("textarea:not([data-testid='textarea-expanded-field'])").GetAttribute("blazor:elementreference")!;

    // ── 1: one alert while the modal is open ────────────────────────────────────────────────
    [Fact]
    public void WhileOpen_OnlyTheModalErrorIsAnAlert_TheInlineOneIsNot()
    {
        var cut = RenderExpandable(p => p.Add(c => c.Error, "Too risky"));
        cut.FindAll("[role='alert']").Should().HaveCount(1, "closed: the inline message is the alert");

        cut.Find(Expand).Click();

        cut.FindAll("[role='alert']").Should().HaveCount(1);
        cut.Find(".tm-textarea-expand__error").GetAttribute("role").Should().Be("alert");
        cut.Find("#" + cut.Find("textarea").GetAttribute("id") + "-error").HasAttribute("role").Should().BeFalse();

        cut.Find("[data-testid='textarea-expand-done']").Click();
        cut.FindAll("[role='alert']").Should().HaveCount(1, "closed again: the inline message announces again");
    }

    [Fact]
    public void AnnounceErrorFalse_NeverRendersAnAlert()
    {
        var cut = RenderExpandable(p => p.Add(c => c.Error, "x").Add(c => c.AnnounceError, false));
        cut.Find(Expand).Click();
        cut.FindAll("[role='alert']").Should().BeEmpty();
    }

    // ── 2: an uncommitted edit is committed before the modal opens ───────────────────────────
    [Fact]
    public void Open_CommitsAnUncommittedInlineEdit_WhenNotImmediate()
    {
        var module = JSInterop.SetupModule(ModulePath);
        module.Setup<TmTextArea.CaretRange>("getSelection", _ => true).SetResult(new TmTextArea.CaretRange(5, 5, "hello typed"));
        var seen = new List<string>();
        var cut = RenderExpandable(p => p.Add(c => c.ValueChanged, EventCallback.Factory.Create<string>(this, v => seen.Add(v))));

        cut.Find(Expand).Click();

        seen.Should().Equal("hello typed");
        cut.FindComponent<TmModal>().Instance.Show.Should().BeTrue();
    }

    [Fact]
    public void Open_Commit_IsNotRepeatedByTheLaterBlurChange_ButALaterRealChangeIs()
    {
        var module = JSInterop.SetupModule(ModulePath);
        module.Setup<TmTextArea.CaretRange>("getSelection", _ => true).SetResult(new TmTextArea.CaretRange(5, 5, "hello typed"));
        var seen = new List<string>();
        var cut = RenderExpandable(p => p.Add(c => c.ValueChanged, EventCallback.Factory.Create<string>(this, v => seen.Add(v))));
        cut.Find(Expand).Click();
        seen.Should().Equal("hello typed");

        cut.Find("textarea:not([data-testid='textarea-expanded-field'])").Change("hello typed");   // the blur `change` of the same text
        seen.Should().Equal("hello typed");

        cut.Find("textarea:not([data-testid='textarea-expanded-field'])").Change("hello typed");   // skipped exactly once
        seen.Should().Equal("hello typed", "hello typed");
    }

    [Fact]
    public void Open_Commit_DoesNotSwallowADifferentChange()
    {
        var module = JSInterop.SetupModule(ModulePath);
        module.Setup<TmTextArea.CaretRange>("getSelection", _ => true).SetResult(new TmTextArea.CaretRange(5, 5, "hello typed"));
        var seen = new List<string>();
        var cut = RenderExpandable(p => p.Add(c => c.ValueChanged, EventCallback.Factory.Create<string>(this, v => seen.Add(v))));
        cut.Find(Expand).Click();

        cut.Find("textarea:not([data-testid='textarea-expanded-field'])").Change("something else");

        seen.Should().Equal("hello typed", "something else");
    }

    [Fact]
    public void ShortcutAttach_IsRetriedOnceBeforeTheNetFallback()
    {
        var module = JSInterop.SetupModule(ModulePath);
        module.SetupVoid("attachShortcut", _ => true).SetException(new JSException("no module"));
        var cut = RenderExpandable();

        module.Invocations.Count(i => i.Identifier == "attachShortcut").Should().Be(2, "one retry, then the fallback for good");
        cut.Find("textarea").Attributes.Select(a => a.Name).Should().Contain(n => n.StartsWith("blazor:onkeydown"));
    }

    [Fact]
    public void Open_DoesNotRaiseValueChanged_WhenTheInlineTextIsAlreadyCommitted_OrImmediate()
    {
        var module = JSInterop.SetupModule(ModulePath);
        module.Setup<TmTextArea.CaretRange>("getSelection", _ => true).SetResult(new TmTextArea.CaretRange(0, 0, "hello"));
        var raised = 0;
        var cut = RenderExpandable(p => p.Add(c => c.ValueChanged, EventCallback.Factory.Create<string>(this, _ => raised++)));
        cut.Find(Expand).Click();
        raised.Should().Be(0);

        var live = Render<TmTextArea>(p => p
            .Add(c => c.AllowExpand, true).Add(c => c.Immediate, true).Add(c => c.Value, "a")
            .Add(c => c.ValueChanged, EventCallback.Factory.Create<string>(this, _ => raised++)));
        module.Setup<TmTextArea.CaretRange>("getSelection", _ => true).SetResult(new TmTextArea.CaretRange(0, 0, "ahead"));
        live.Find(Expand).Click();
        raised.Should().Be(0, "an Immediate field has already reported every keystroke");
    }

    // ── 3: the chord is a JS listener; .NET handles it only as the fallback ──────────────────
    [Fact]
    public void WithTheModule_TheShortcutIsAttachedOnce_AndNoNetKeydownHandlerIsRendered()
    {
        var module = JSInterop.SetupModule(ModulePath);
        var cut = RenderExpandable();

        module.Invocations.Count(i => i.Identifier == "attachShortcut").Should().Be(1);
        cut.Find("textarea").Attributes.Select(a => a.Name).Should().NotContain(n => n.StartsWith("blazor:onkeydown"));
        cut.Render(p => p.Add(c => c.Value, "again"));
        module.Invocations.Count(i => i.Identifier == "attachShortcut").Should().Be(1, "a re-render does not re-attach");
    }

    [Fact]
    public async Task OnExpandShortcut_OpensTheModal_ButNotWhenDisabled()
    {
        JSInterop.SetupModule(ModulePath);
        var cut = RenderExpandable();
        await cut.InvokeAsync(() => cut.Instance.OnExpandShortcut());
        cut.FindComponent<TmModal>().Instance.Show.Should().BeTrue();

        var off = RenderExpandable(p => p.Add(c => c.Disabled, true));
        await off.InvokeAsync(() => off.Instance.OnExpandShortcut());
        off.FindAll(".tm-modal-overlay").Should().BeEmpty();
    }

    [Fact]
    public async Task OnExpandShortcut_OpensAReadOnlyField()
    {
        JSInterop.SetupModule(ModulePath);
        var cut = RenderExpandable(p => p.Add(c => c.ReadOnly, true));
        await cut.InvokeAsync(() => cut.Instance.OnExpandShortcut());
        cut.Find(Big).HasAttribute("readonly").Should().BeTrue();
    }

    [Fact]
    public void WhenTheShortcutCannotBeAttached_TheNetKeydownFallbackTakesOver()
    {
        var module = JSInterop.SetupModule(ModulePath);
        module.SetupVoid("attachShortcut", _ => true).SetException(new JSException("no module"));
        var cut = RenderExpandable();

        cut.Find("textarea").KeyDown(new KeyboardEventArgs { Key = "F", CtrlKey = true });
        cut.FindAll(".tm-modal-overlay").Should().BeEmpty();
        cut.Find("textarea").KeyDown(new KeyboardEventArgs { Key = "x", CtrlKey = true, ShiftKey = true });
        cut.FindAll(".tm-modal-overlay").Should().BeEmpty();

        cut.Find("textarea").KeyDown(new KeyboardEventArgs { Key = "F", CtrlKey = true, ShiftKey = true });
        cut.FindComponent<TmModal>().Instance.Show.Should().BeTrue();
    }

    [Fact]
    public void Fallback_KeepsAHostKeydownHandler_AndDoesNotReplaceIt()
    {
        var module = JSInterop.SetupModule(ModulePath);
        module.SetupVoid("attachShortcut", _ => true).SetException(new JSException("no module"));
        var hostCalls = 0;
        var cut = RenderExpandable(p => p.AddUnmatched("onkeydown", EventCallback.Factory.Create<KeyboardEventArgs>(this, _ => hostCalls++)));

        cut.Find("textarea").KeyDown(new KeyboardEventArgs { Key = "a" });

        hostCalls.Should().Be(1, "documented: with a host onkeydown the .NET fallback chord is not installed");
    }

    [Fact]
    public async Task WithTheModule_AHostKeydownHandlerAndTheChordCoexist()
    {
        JSInterop.SetupModule(ModulePath);
        var hostCalls = 0;
        var cut = RenderExpandable(p => p.AddUnmatched("onkeydown", EventCallback.Factory.Create<KeyboardEventArgs>(this, _ => hostCalls++)));

        cut.Find("textarea").KeyDown(new KeyboardEventArgs { Key = "a" });
        await cut.InvokeAsync(() => cut.Instance.OnExpandShortcut());

        hostCalls.Should().Be(1);
        cut.FindComponent<TmModal>().Instance.Show.Should().BeTrue();
    }

    [Fact]
    public async Task Dispose_DetachesTheShortcut_AndSurvivesACancelledCircuit()
    {
        var module = JSInterop.SetupModule(ModulePath);
        module.SetupVoid("detachShortcut", _ => true).SetException(new TaskCanceledException());
        var cut = RenderExpandable();

        var dispose = async () => await cut.Instance.DisposeAsync();

        await dispose.Should().NotThrowAsync();
        module.Invocations.Should().Contain(i => i.Identifier == "detachShortcut");
    }

    // ── 4/5: caret goes back to the INLINE element after Done ────────────────────────────────
    [Fact]
    public void Done_RestoresTheSelectionOnTheInlineElement()
    {
        var module = JSInterop.SetupModule(ModulePath);
        module.Setup<TmTextArea.CaretRange>("getSelection", _ => true).SetResult(new TmTextArea.CaretRange(2, 4, "hello"));
        var cut = RenderExpandable();
        var inline = InlineRef(cut);
        cut.Find(Expand).Click();
        module.Invocations.Where(i => i.Identifier == "setSelection").Should().HaveCount(1, "open: the big field");

        cut.Find("[data-testid='textarea-expand-done']").Click();

        var restores = module.Invocations.Where(i => i.Identifier == "setSelection").ToList();
        restores.Should().HaveCount(2);
        ((ElementReference)restores[1].Arguments[0]!).Id.Should().Be(inline);
        restores[1].Arguments[1].Should().Be(2);
        restores[1].Arguments[2].Should().Be(4);
    }

    // ── 7: Disabled while open closes it (uncontrolled) ─────────────────────────────────────
    [Fact]
    public void Uncontrolled_DisabledWhileOpen_ClosesTheModal()
    {
        var cut = RenderExpandable();
        cut.Find(Expand).Click();
        cut.FindComponent<TmModal>().Instance.Show.Should().BeTrue();

        cut.Render(p => p.Add(c => c.Disabled, true));

        cut.FindAll(".tm-modal-overlay").Should().BeEmpty();
    }

    [Fact]
    public void AllowExpandTurnedOffWhileOpen_ClosesTheModal_AndRemovesTheButton()
    {
        var cut = RenderExpandable();
        cut.Find(Expand).Click();

        cut.Render(p => p.Add(c => c.AllowExpand, false));

        cut.FindAll(".tm-modal-overlay").Should().BeEmpty();
        cut.FindAll(Expand).Should().BeEmpty();
    }

    // ── 8: controlled + forced close reports it once ────────────────────────────────────────
    [Fact]
    public void Controlled_DisabledForcesTheClose_AndRaisesExpandedChangedFalseOnce()
    {
        var requested = new List<bool>();
        var cut = RenderExpandable(p => p
            .Add(c => c.Expanded, true)
            .Add(c => c.ExpandedChanged, EventCallback.Factory.Create<bool>(this, v => requested.Add(v))));
        cut.FindComponent<TmModal>().Instance.Show.Should().BeTrue();
        requested.Should().BeEmpty();

        cut.Render(p => p.Add(c => c.Disabled, true));
        cut.FindAll(".tm-modal-overlay").Should().BeEmpty();
        requested.Should().Equal(false);

        cut.Render(p => p.Add(c => c.Value, "other"));
        cut.Render(p => p.Add(c => c.Value, "another"));
        requested.Should().Equal(false);   // once, not on every render

        cut.Render(p => p.Add(c => c.Expanded, false));
        cut.Render(p => p.Add(c => c.Expanded, true));
        requested.Should().Equal(false, false);   // a NEW request to open a disabled field is refused once more
    }

    // ── 6: the default DOM is exactly today's ───────────────────────────────────────────────
    [Fact]
    public void DefaultMarkup_IsTheOriginalDom()
    {
        var cut = Render<TmTextArea>(p => p.Add(c => c.Id, "ta"));

        cut.MarkupMatches("""
            <div class="tm-input-wrapper ">
              <textarea id="ta"
                        rows="3" tabindex="0" class="tm-input tm-textarea" value=""
                        blazor:onchange blazor:oninput></textarea>
            </div>
            """);
    }

    [Fact]
    public void ClassAndErrorMarkup_IsTheOriginalDom()
    {
        var cut = Render<TmTextArea>(p => p.Add(c => c.Id, "ta").Add(c => c.Class, "x").Add(c => c.Error, "Bad").Add(c => c.Label, "L"));

        cut.MarkupMatches("""
            <div class="tm-input-wrapper x">
              <label for="ta" class="tm-input-label">L</label>
              <textarea id="ta"
                        rows="3" tabindex="0" aria-invalid="true" aria-describedby="ta-error"
                        class="tm-input tm-textarea tm-input-error" value=""
                        blazor:onchange blazor:oninput></textarea>
              <div id="ta-error" data-testid="error-message" class="tm-input-error-message" role="alert">Bad</div>
            </div>
            """);
    }
}
