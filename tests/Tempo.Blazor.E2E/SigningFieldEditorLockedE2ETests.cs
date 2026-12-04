using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 35 (decision <c>SIGNING-LOCKED-FIELDS-READONLY</c>): the field editor
/// panel on <c>/signing-components</c> - named option rows (axe <c>label</c>), a visible lock note that
/// describes the locked root, locked text editors that are <c>readonly</c> (full contrast, in the Tab order,
/// closed to typing, paste and drop), and a 390 px layout whose option rows do not clip.
/// </summary>
[TestClass]
[TestCategory("WASM")]
public sealed class SigningFieldEditorLockedE2ETests : WasmTestBase
{
    private const string AxeCdn = "https://cdnjs.cloudflare.com/ajax/libs/axe-core/4.10.2/axe.min.js";
    private const string LockedCard = "[data-testid='field-editor-readonly-card']";
    private const string EditableCard = "[data-testid='field-editor-panel']";

    private readonly List<string> _clientErrors = [];

    private async Task<IPage> OpenAsync(int width = 1440, int height = 1200, bool touch = false)
    {
        var page = await OpenAppPageAsync(
            $"{BaseUrl}/signing-components",
            new BrowserNewContextOptions
            {
                ViewportSize = new ViewportSize { Width = width, Height = height },
                Locale = "en-US",
                IgnoreHTTPSErrors = true,
                HasTouch = touch,
                IsMobile = touch,
                Permissions = ["clipboard-read", "clipboard-write"],
            },
            context => context.AddInitScriptAsync(
                "localStorage.setItem('tm-demo-culture', 'en'); document.cookie = 'tm-demo-culture=en;path=/;max-age=31536000;samesite=lax';"));
        page.PageError += (_, error) => { lock (_clientErrors) _clientErrors.Add("PAGEERROR: " + error); };
        await page.Locator(LockedCard).WaitForAsync(new LocatorWaitForOptions { Timeout = 30000 });
        return page;
    }

    [TestMethod]
    [Description("axe wcag2a/2aa: no label / name / reference violations on the editable and the locked field editor card, light and dark")]
    public async Task FieldEditor_Axe_NoLabelViolations_LightAndDark()
    {
        var page = await OpenAsync();
        await page.AddScriptTagAsync(new PageAddScriptTagOptions { Url = AxeCdn });

        foreach (var dark in new[] { false, true })
        {
            await EnsureDemoThemeAsync(page, dark ? "dark" : "light");
            foreach (var card in new[] { EditableCard, LockedCard })
            {
                await page.Locator(card).First.ScrollIntoViewIfNeededAsync();
                await WaitForLayoutToSettleAsync(page, card);
                var violations = await page.EvaluateAsync<string[]>(
                    """
                    async (selector) => {
                        const host = document.querySelector(selector);
                        await new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)));
                        const result = await axe.run(host, {
                            runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa'] },
                            resultTypes: ['violations']
                        });
                        return result.violations
                            .map(v => `${v.impact}: ${v.id} - ${v.help} (${v.nodes.map(n => n.target.join(' ')).join('; ')})`);
                    }
                    """,
                    card);
                Assert.AreEqual(0, violations.Length,
                    $"axe wcag2a/2aa violations on {card} ({(dark ? "dark" : "light")}):" + Environment.NewLine
                    + string.Join(Environment.NewLine, violations));
            }
        }

        AssertNoClientErrors();
    }

    [TestMethod]
    [Description("Option rows: the value input and the row buttons carry an ordinal accessible name")]
    public async Task OptionRows_AreNamedByPosition()
    {
        var page = await OpenAsync();
        var row = page.Locator(EditableCard).Locator(".tm-signing-field-editor-panel__option-row").Nth(1);
        await Assertions.Expect(row.Locator(".tm-signing-field-editor-panel__option-value")).ToHaveAttributeAsync("aria-label", "Option 2 value");
        await Assertions.Expect(row.Locator(".tm-signing-field-editor-panel__move-option-up")).ToHaveAttributeAsync("aria-label", "Move option 2 up");
        await Assertions.Expect(row.Locator(".tm-signing-field-editor-panel__move-option-down")).ToHaveAttributeAsync("aria-label", "Move option 2 down");
        await Assertions.Expect(row.Locator(".tm-signing-field-editor-panel__remove-option")).ToHaveAttributeAsync("aria-label", "Remove option 2");
    }

    [TestMethod]
    [Description("The locked root is named by its title and described by the visible lock note")]
    public async Task LockedPanel_RootIsNamedAndDescribed()
    {
        var page = await OpenAsync();
        var aside = page.Locator(LockedCard).Locator("aside.tm-signing-field-editor-panel");

        var names = await aside.EvaluateAsync<string[]>(
            """
            aside => {
                const text = id => (document.getElementById(id) || {}).textContent?.trim() ?? null;
                return [text(aside.getAttribute('aria-labelledby')), text(aside.getAttribute('aria-describedby'))];
            }
            """);
        Assert.AreEqual("Country", names[0], "aria-labelledby resolves to the panel title");
        StringAssert.Contains(names[1] ?? string.Empty, "locked", "aria-describedby resolves to the lock note");
        await Assertions.Expect(page.Locator(LockedCard).Locator(".tm-signing-field-editor-panel__lock-note")).ToBeVisibleAsync();

        // The editable card has neither a lock note nor a description.
        var editable = page.Locator(EditableCard).First;
        Assert.IsNull(await editable.GetAttributeAsync("aria-describedby"));
        Assert.AreEqual(0, await editable.Locator(".tm-signing-field-editor-panel__lock-note").CountAsync());
    }

    [TestMethod]
    [Description("Locked values (text, number, select) read at 4.5:1 or better, light and dark")]
    public async Task LockedTextValues_HaveReadableContrast()
    {
        var page = await OpenAsync();
        foreach (var dark in new[] { false, true })
        {
            await EnsureDemoThemeAsync(page, dark ? "dark" : "light");
            await page.Locator(LockedCard).ScrollIntoViewIfNeededAsync();
            await WaitForLayoutToSettleAsync(page, LockedCard);
            var ratios = await page.Locator(LockedCard).EvaluateAsync<double[]>(
                """
                card => {
                    const canvas = document.createElement('canvas');
                    canvas.width = canvas.height = 1;
                    const ctx = canvas.getContext('2d', { willReadFrequently: true });
                    const rgba = css => {
                        ctx.clearRect(0, 0, 1, 1);
                        ctx.fillStyle = '#000';
                        ctx.fillStyle = css;
                        ctx.fillRect(0, 0, 1, 1);
                        return [...ctx.getImageData(0, 0, 1, 1).data];
                    };
                    const lum = ([r, g, b]) => {
                        const f = c => { c /= 255; return c <= 0.03928 ? c / 12.92 : Math.pow((c + 0.055) / 1.055, 2.4); };
                        return 0.2126 * f(r) + 0.7152 * f(g) + 0.0722 * f(b);
                    };
                    return [...card.querySelectorAll('input[readonly], textarea[readonly], select[aria-readonly="true"]')].map(el => {
                        const cs = getComputedStyle(el);
                        // the effective surface: the first ancestor with an opaque fill (a number input's own
                        // background is transparent over its wrapper's readonly fill)
                        let surface = el;
                        let bg = rgba(getComputedStyle(surface).backgroundColor);
                        while (bg[3] < 255 && surface.parentElement) {
                            surface = surface.parentElement;
                            bg = rgba(getComputedStyle(surface).backgroundColor);
                        }
                        const fg = rgba(cs.color);
                        const [l1, l2] = [lum(fg), lum(bg)].sort((a, b) => b - a);
                        return (l1 + 0.05) / (l2 + 0.05);
                    });
                }
                """);
            Assert.IsTrue(ratios.Length >= 8, "the locked card renders several readonly text editors, number inputs and selects");
            foreach (var ratio in ratios)
            {
                Assert.IsTrue(ratio >= 4.5, $"a locked text value has contrast {ratio:0.00}:1 ({(dark ? "dark" : "light")}), expected >= 4.5");
            }
        }
    }

    [TestMethod]
    [Description("Tab walks through the locked text editors and selects; no editing button is rendered")]
    public async Task LockedPanel_TabReachesTheReadonlyEditors()
    {
        var page = await OpenAsync();
        await page.Locator(LockedCard).ScrollIntoViewIfNeededAsync();
        await page.Locator(LockedCard).EvaluateAsync("card => { const h = card.querySelector('h3'); h.setAttribute('tabindex', '-1'); h.focus(); }");

        var visited = new List<string>();
        for (var i = 0; i < 40; i++)
        {
            await page.Keyboard.PressAsync("Tab");
            var info = await page.EvaluateAsync<string[]>(
                "() => { const a = document.activeElement; const card = a.closest(\"[data-testid='field-editor-readonly-card']\"); return [card ? 'in' : 'out', a.className || a.tagName]; }");
            if (info[0] == "out")
            {
                break;
            }

            visited.Add(info[1]);
        }

        string All() => string.Join(" | ", visited);
        StringAssert.Contains(All(), "tm-signing-field-editor-panel__name", "the locked name editor is in the Tab order");
        StringAssert.Contains(All(), "tm-signing-field-editor-panel__field-title-input");
        StringAssert.Contains(All(), "tm-signing-field-editor-panel__description");
        Assert.AreEqual(2, visited.Count(c => c.Contains("tm-signing-field-editor-panel__option-value")), "both option values are reachable");
        StringAssert.Contains(All(), "tm-signing-field-editor-panel__type", "a readonly select stays a tab stop");
        Assert.IsFalse(All().Contains("tm-signing-field-editor-panel__remove-option"), "a locked panel renders no editing buttons");
    }

    [TestMethod]
    [Description("A locked field cannot be edited by typing, by paste or by dropping text on it")]
    public async Task LockedPanel_RejectsTypingPasteAndDrop()
    {
        var page = await OpenAsync();
        var card = page.Locator(LockedCard);
        await card.ScrollIntoViewIfNeededAsync();
        await WaitForLayoutToSettleAsync(page, LockedCard);

        var name = card.Locator(".tm-signing-field-editor-panel__name");
        var description = card.Locator(".tm-signing-field-editor-panel__description");
        var optionValue = card.Locator(".tm-signing-field-editor-panel__option-value").First;
        var fontSize = card.Locator(".tm-signing-field-editor-panel__font-size");
        await Assertions.Expect(name).ToHaveValueAsync("Country");

        // Positive controls first: the same keyboard, clipboard and IME-style insertion DO change an editable
        // input, otherwise "nothing happened" would also be what a broken harness looks like.
        await page.EvaluateAsync(
            """
            () => {
                const control = document.createElement('input');
                control.id = 'tm-edit-control';
                control.setAttribute('aria-label', 'edit control');
                control.style.cssText = 'position:fixed;right:8px;top:190px;width:220px;z-index:99999;background:#fff;color:#000';
                document.body.appendChild(control);
                return navigator.clipboard.writeText('PASTED');
            }
            """);
        var editControl = page.Locator("#tm-edit-control");
        await editControl.ClickAsync();
        await page.Keyboard.TypeAsync("typed");
        Assert.AreEqual("typed", await editControl.InputValueAsync(), "control: typing reaches an editable input");
        await page.Keyboard.InsertTextAsync("+inserted");
        Assert.AreEqual("typed+inserted", await editControl.InputValueAsync(), "control: InsertText reaches an editable input");
        await page.Keyboard.PressAsync("ControlOrMeta+A");
        await page.Keyboard.PressAsync("ControlOrMeta+V");
        Assert.AreEqual("PASTED", await editControl.InputValueAsync(), "control: paste reaches an editable input");

        // typing and an inserted text (what an IME or the OS emoji picker does)
        await name.ClickAsync();
        await page.Keyboard.TypeAsync("typed");
        await page.Keyboard.InsertTextAsync("inserted");
        await Assertions.Expect(name).ToHaveValueAsync("Country");

        // paste
        foreach (var target in new[] { name, description, optionValue, fontSize })
        {
            var before = await target.InputValueAsync();
            await target.ClickAsync();
            await page.Keyboard.PressAsync("ControlOrMeta+A");
            await page.Keyboard.PressAsync("ControlOrMeta+V");
            Assert.AreEqual(before, await target.InputValueAsync(), "paste into a locked editor changes nothing");
        }

        // drop: a real pointer drag (native HTML5 drag-and-drop) of a draggable carrying text. First prove the
        // harness on an editable control, otherwise "nothing happened" would also be what a broken drag looks like.
        await card.EvaluateAsync(
            """
            card => {
                const control = document.createElement('input');
                control.id = 'tm-drop-control';
                control.setAttribute('aria-label', 'drop control');
                control.style.cssText = 'position:fixed;right:8px;top:140px;width:220px;z-index:99999;background:#fff;color:#000';
                document.body.appendChild(control);
                const source = document.createElement('div');
                source.id = 'tm-drop-source';
                source.draggable = true;
                source.textContent = 'DROPPED';
                source.style.cssText = 'position:fixed;right:8px;top:90px;width:220px;padding:8px;z-index:99999;background:#ff0;color:#000';
                source.addEventListener('dragstart', e => { e.dataTransfer.setData('text/plain', 'DROPPED'); e.dataTransfer.effectAllowed = 'copy'; });
                document.body.appendChild(source);
            }
            """);
        var source = page.Locator("#tm-drop-source");
        var control = page.Locator("#tm-drop-control");
        await source.DragToAsync(control);
        StringAssert.Contains(await control.InputValueAsync(), "DROPPED", "control: the drag harness drops text into an editable input");

        var nameBefore = await name.InputValueAsync();
        await name.EvaluateAsync("e => e.scrollIntoView({ block: 'center' })");
        await source.DragToAsync(name);
        Assert.AreEqual(nameBefore, await name.InputValueAsync(), "a drop on a locked text editor changes nothing");
        var optionBefore = await optionValue.InputValueAsync();
        await optionValue.EvaluateAsync("e => e.scrollIntoView({ block: 'center' })");
        await source.DragToAsync(optionValue);
        Assert.AreEqual(optionBefore, await optionValue.InputValueAsync(), "a drop on a locked option value changes nothing");

        AssertNoClientErrors();
    }

    [TestMethod]
    [Description("390 px: the option rows stack without clipping and the page does not scroll sideways")]
    public async Task Phone390_OptionRows_DoNotClip()
    {
        var page = await OpenAsync(390, 844, touch: true);
        foreach (var card in new[] { EditableCard, LockedCard })
        {
            var locator = page.Locator(card).First;
            await locator.ScrollIntoViewIfNeededAsync();
            await WaitForLayoutToSettleAsync(page, card);

            var clipped = await locator.EvaluateAsync<string[]>(
                """
                root => [...root.querySelectorAll('.tm-signing-field-editor-panel__option-row')].flatMap((row, index) => {
                    const box = row.getBoundingClientRect();
                    const bad = [];
                    if (row.scrollWidth > row.clientWidth + 1) bad.push(`row ${index + 1} overflows`);
                    for (const child of row.children) {
                        const rect = child.getBoundingClientRect();
                        if (rect.width < 1 || rect.height < 1) bad.push(`row ${index + 1}: ${child.className} collapsed`);
                        if (rect.left < box.left - 1 || rect.right > box.right + 1) bad.push(`row ${index + 1}: ${child.className} outside the row`);
                    }
                    return bad;
                })
                """);
            Assert.AreEqual(0, clipped.Length, $"option rows clip on {card}: {string.Join("; ", clipped)}");
        }

        var overflow = await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > document.documentElement.clientWidth");
        Assert.IsFalse(overflow, "the field editor cards must not stretch the page horizontally");
        AssertNoClientErrors();
    }

    private void AssertNoClientErrors()
    {
        lock (_clientErrors)
        {
            Assert.IsTrue(_clientErrors.Count == 0, "Unhandled client-side errors occurred:\n" + string.Join("\n", _clientErrors));
        }
    }
}
