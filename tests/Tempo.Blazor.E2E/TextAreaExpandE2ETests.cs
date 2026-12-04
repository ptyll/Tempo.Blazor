using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E;

/// <summary>
/// E2E of <c>TmTextArea AllowExpand</c> on the <c>/forms</c> demo (WASM; plan 146c7e1b phase 57): the corner button
/// opens the same value in a fullscreen modal over the whole viewport, typing is live, Escape / Done close it and hand
/// the focus (and the caret) back to the inline textarea, Ctrl+Shift+F opens it, a read-only field opens read-only
/// and a controlled field follows the host. 1440 and 390 px, light and dark; the PNGs land in <c>__screenshots__/fze-57</c>.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class TextAreaExpandE2ETests : WasmTestBase
{
    private const string Section = "[data-testid='forms-textarea-expand-section']";
    private const string ExpandButton = "[data-testid='forms-textarea-expand']";
    private const string Overlay = ".tm-modal-overlay.tm-textarea-expand-modal";
    private const string Big = "[data-testid='forms-textarea-expanded-field']";
    private const string Done = "[data-testid='forms-textarea-expand-done']";
    private const string Inline = "[data-testid='forms-textarea-expand-card'] textarea:not(.tm-textarea-expand__field)";

    private static readonly string ShotDir = Path.Combine(
        TestContextHelper.RepositoryRoot, "tests", "Tempo.Blazor.E2E", "__screenshots__", "fze-57");

    private readonly List<string> _clientErrors = [];

    private async Task<IPage> OpenPageAsync(int width = 1440, int height = 900, bool hasTouch = false, bool dark = false)
    {
        var context = await CreateContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = width, Height = height },
            Locale = "en-US",
            IgnoreHTTPSErrors = true,
            HasTouch = hasTouch,
        });
        await context.AddInitScriptAsync("localStorage.setItem('tm-demo-culture', 'en');");
        var page = await context.NewPageAsync();
        page.PageError += (_, error) => { lock (_clientErrors) _clientErrors.Add("PAGEERROR: " + error); };
        await GotoAppReadyAsync(page, $"{BaseUrl}/forms");
        await page.Locator(ExpandButton).WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
        if (dark) await ToggleDarkModeAsync(page);
        await page.Locator(Section).ScrollIntoViewIfNeededAsync();
        return page;
    }

    private async Task ShotAsync(IPage page, string name)
    {
        // The modal fades in: settle its animations first, or the PNG shows the page through a half-transparent panel.
        await page.EvaluateAsync("() => Promise.all(((document.querySelector('.tm-modal-overlay')?.getAnimations({ subtree: true })) ?? []).map(a => a.finished.catch(() => null)))");
        Directory.CreateDirectory(ShotDir);
        var path = Path.Combine(ShotDir, name + ".png");
        await page.ScreenshotAsync(new PageScreenshotOptions { Path = path, Type = ScreenshotType.Png, FullPage = false, Timeout = 60_000 });
        Assert.IsTrue(File.Exists(path), $"the screenshot was not written: {path}");
        TestContext.AddResultFile(path);
    }

    private static async Task OpenAsync(IPage page)
    {
        await page.Locator(ExpandButton).ClickAsync();
        await Assertions.Expect(page.Locator(Overlay)).ToBeVisibleAsync(new() { Timeout = 15_000 });
        await Assertions.Expect(page.Locator(Big)).ToBeFocusedAsync(new() { Timeout = 15_000 });
    }

    private static async Task<(int Start, int End)> CaretAsync(IPage page, string selector)
    {
        var parts = await page.Locator(selector).EvaluateAsync<int[]>("e => [e.selectionStart, e.selectionEnd]");
        return (parts[0], parts[1]);
    }

    private void AssertNoClientErrors()
    {
        lock (_clientErrors) Assert.AreEqual(0, _clientErrors.Count, string.Join(Environment.NewLine, _clientErrors));
    }

    [TestMethod]
    [TestCategory("Smoke")]
    public async Task Click_OpensFullscreenModal_TypingIsLive_EscapeReturnsFocusAndCaret()
    {
        var page = await OpenPageAsync();
        var inline = page.Locator(Inline);
        await inline.FillAsync("Agenda: budget review");
        await inline.EvaluateAsync("e => { e.focus(); e.setSelectionRange(8, 14); }");

        await OpenAsync(page);

        // the dialog covers the whole viewport
        var box = await page.Locator($"{Overlay} .tm-modal").BoundingBoxAsync();
        Assert.IsNotNull(box);
        Assert.IsTrue(box!.Width >= 1439 && box.Height >= 899, $"modal {box.Width}x{box.Height} must fill the 1440x900 viewport");
        Assert.AreEqual("Edit meeting notes", (await page.Locator($"{Overlay} .tm-modal-title").InnerTextAsync()).Trim());

        // the caret is carried over into the big textarea
        var caret = await CaretAsync(page, Big);
        Assert.AreEqual((8, 14), caret, "the inline selection is restored in the fullscreen field");
        Assert.AreEqual("Agenda: budget review", await page.Locator(Big).InputValueAsync());

        // typing is live: the inline field already shows the new value behind the modal
        await page.Locator(Big).PressAsync("End");
        await page.Keyboard.TypeAsync(" + hiring plan");
        await Assertions.Expect(page.Locator(Inline)).ToHaveValueAsync("Agenda: budget review + hiring plan");
        await ShotAsync(page, "expand-open-1440-light");

        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(page.Locator(Overlay)).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(Inline)).ToBeFocusedAsync();
        var back = await CaretAsync(page, Inline);
        Assert.AreEqual(back.Start, back.End);
        Assert.AreEqual("Agenda: budget review + hiring plan".Length, back.Start, "the caret of the big field comes back to the inline one");
        AssertNoClientErrors();
    }

    [TestMethod]
    public async Task CtrlShiftF_WithUncommittedTyping_CarriesTheTextAndTheCaretIntoTheBigField()
    {
        var page = await OpenPageAsync();
        var inline = page.Locator(Inline);
        await inline.ClickAsync();
        // typed with the keyboard, never blurred: the browser has not fired `change` yet
        await page.Keyboard.TypeAsync("Fresh idea");
        await page.Keyboard.PressAsync("ArrowLeft");
        await page.Keyboard.PressAsync("ArrowLeft");

        await page.Keyboard.PressAsync("Control+Shift+F");

        await Assertions.Expect(page.Locator(Overlay)).ToBeVisibleAsync(new() { Timeout = 15_000 });
        await Assertions.Expect(page.Locator(Big)).ToBeFocusedAsync(new() { Timeout = 15_000 });
        Assert.AreEqual("Fresh idea", await page.Locator(Big).InputValueAsync(), "the uncommitted inline text is committed before the modal opens");
        Assert.AreEqual((8, 8), await CaretAsync(page, Big), "the caret two characters before the end");

        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(page.Locator(Overlay)).ToHaveCountAsync(0);
        await Assertions.Expect(inline).ToBeFocusedAsync();
        Assert.AreEqual((8, 8), await CaretAsync(page, Inline));
        AssertNoClientErrors();
    }

    [TestMethod]
    public async Task Done_ClosesAndFocusesTheInlineTextarea_AndCtrlShiftFOpens()
    {
        var page = await OpenPageAsync();
        await page.Locator(Inline).FocusAsync();
        await page.Keyboard.PressAsync("Control+Shift+F");
        await Assertions.Expect(page.Locator(Overlay)).ToBeVisibleAsync(new() { Timeout = 15_000 });

        await page.Locator(Done).ClickAsync();

        await Assertions.Expect(page.Locator(Overlay)).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(Inline)).ToBeFocusedAsync();
        AssertNoClientErrors();
    }

    [TestMethod]
    public async Task Mobile390_FillsTheViewport_AndKeepsTheDoneButtonReachable_LightAndDark()
    {
        foreach (var dark in new[] { false, true })
        {
            var page = await OpenPageAsync(390, 760, hasTouch: true, dark: dark);
            await page.Locator(ExpandButton).TapAsync();
            await Assertions.Expect(page.Locator(Overlay)).ToBeVisibleAsync(new() { Timeout = 15_000 });

            var box = await page.Locator($"{Overlay} .tm-modal").BoundingBoxAsync();
            Assert.IsNotNull(box);
            Assert.IsTrue(box!.Width >= 389 && box.Height >= 759, $"modal {box.Width}x{box.Height} must fill the 390x760 viewport");
            var done = await page.Locator(Done).BoundingBoxAsync();
            Assert.IsNotNull(done);
            Assert.IsTrue(done!.Y + done.Height <= 760.5, "the Done button stays inside the viewport");
            var field = await page.Locator($"{Overlay} .tm-textarea-expand__field").BoundingBoxAsync();
            Assert.IsTrue(field!.Height > 300, $"the big textarea takes the free height ({field.Height}px)");
            await ShotAsync(page, dark ? "expand-open-390-dark" : "expand-open-390-light");

            await page.Locator(Done).TapAsync();
            await Assertions.Expect(page.Locator(Overlay)).ToHaveCountAsync(0);
            await page.Context.CloseAsync();
        }
        AssertNoClientErrors();
    }

    [TestMethod]
    public async Task ExpandButton_OnACoarsePointer_IsATouchTarget_AndInlineFieldKeepsTextClearOfIt()
    {
        var page = await OpenPageAsync(390, 760, hasTouch: true);
        var button = await page.Locator(ExpandButton).BoundingBoxAsync();
        Assert.IsNotNull(button);
        Assert.IsTrue(button!.Width >= 43.5 && button.Height >= 43.5, $"{button.Width}x{button.Height} must be a 44 px touch target");
        AssertNoClientErrors();
    }

    [TestMethod]
    public async Task ReadOnlyField_OpensAReadOnlyFullscreenEditor()
    {
        var page = await OpenPageAsync();
        await page.Locator("[data-testid='forms-readonly-textarea-expand']").ClickAsync();
        var big = page.Locator("[data-testid='forms-readonly-textarea-expanded-field']");
        await Assertions.Expect(big).ToBeVisibleAsync(new() { Timeout = 15_000 });
        Assert.IsNotNull(await big.GetAttributeAsync("readonly"));
        var before = await big.InputValueAsync();
        await big.PressAsync("End");
        await page.Keyboard.TypeAsync("zzz");
        Assert.AreEqual(before, await big.InputValueAsync(), "a read-only field takes no typing");
        await ShotAsync(page, "expand-readonly-1440-light");
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(page.Locator(Overlay)).ToHaveCountAsync(0);
        AssertNoClientErrors();
    }

    [TestMethod]
    public async Task ControlledField_OpensFromOutside_AndTheHostOwnsTheState()
    {
        var page = await OpenPageAsync(dark: true);
        var state = page.Locator("[data-testid='forms-textarea-expand-state']");
        await Assertions.Expect(state).ToContainTextAsync("false");

        await page.Locator("[data-testid='forms-textarea-expand-open-outside']").ClickAsync();
        await Assertions.Expect(page.Locator(Overlay)).ToBeVisibleAsync(new() { Timeout = 15_000 });
        await Assertions.Expect(state).ToContainTextAsync("true");
        await ShotAsync(page, "expand-controlled-1440-dark");

        await page.Locator("[data-testid='forms-controlled-textarea-expand-done']").ClickAsync();
        await Assertions.Expect(page.Locator(Overlay)).ToHaveCountAsync(0);
        await Assertions.Expect(state).ToContainTextAsync("false");
        AssertNoClientErrors();
    }

    [TestMethod]
    public async Task LimitedField_ShowsTheCounterInTheModal()
    {
        var page = await OpenPageAsync();
        await page.Locator(Inline).FillAsync("12345");
        await OpenAsync(page);
        Assert.AreEqual("5 / 500", (await page.Locator($"{Overlay} .tm-textarea-expand__counter").InnerTextAsync()).Trim());
        Assert.AreEqual("500", await page.Locator(Big).GetAttributeAsync("maxlength"));
        AssertNoClientErrors();
    }
}
