using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Microsoft.Playwright;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Plan 48c82ec9 Fáze 7 / TG-028 — the Notion block handle stays inside the page content box
/// at 320 / 390 / 768 / 1024. Narrow pages keep one grip; coarse pointers are 44 px, fine ≥24 px.
/// Show the handle by focusing/tapping a block (never inject <c>.tm-notion-handle--visible</c>).
/// Close every context after a size/theme block.
/// </summary>
[TestClass]
[TestCategory("WASM")]
[DoNotParallelize]
public sealed class NotionBlockHandlePhase7E2ETests : WasmTestBase
{
    private string ShotDir
        => Path.Combine(FindRepoRoot(), "tests", "Tempo.Blazor.E2E", "TestResults", "notion-handle-phase7");

    [TestInitialize]
    public void EnsureShotDir() => Directory.CreateDirectory(ShotDir);

    [TestMethod]
    [Description("TG-028: at 320/390/768/1024 the handle stays inside the page, one grip on a narrow card, menus stay in view")]
    public async Task Handle_StaysInsideThePage_At320And390And768And1024_LightAndDark()
    {
        foreach (var (width, height, touch) in new[] { (320, 700, true), (390, 844, true), (768, 1024, true), (1024, 768, false) })
        {
            foreach (var dark in new[] { false, true })
            {
                var page = await OpenAsync(width, height, touch);
                await EnsureDemoThemeAsync(page, dark ? "dark" : "light");

                var block = page.Locator("[data-notion-block]").First;
                await block.WaitForAsync(new LocatorWaitForOptions { Timeout = 15_000 });
                await RevealHandleAsync(page, block, touch);

                var handle = page.Locator(".tm-notion-handle").First;
                await Assertions.Expect(handle).ToBeVisibleAsync(new() { Timeout = 5_000 });

                var geometry = await page.EvaluateAsync<HandleGeometry>(
                    """
                    () => {
                        const pageEl = document.querySelector('.tm-notion-page');
                        const content = document.querySelector('.tm-notion-page__content');
                        const block = document.querySelector('[data-notion-block]');
                        const handle = block?.querySelector('.tm-notion-handle');
                        const add = handle?.querySelector('.tm-notion-handle__add');
                        const drag = handle?.querySelector('.tm-notion-handle__drag');
                        const menu = handle?.querySelector('.tm-notion-handle__menu');
                        const pageBox = pageEl.getBoundingClientRect();
                        const contentBox = content.getBoundingClientRect();
                        const handleBox = handle.getBoundingClientRect();
                        const addBox = add?.getBoundingClientRect();
                        const dragBox = drag?.getBoundingClientRect();
                        const menuBox = menu.getBoundingClientRect();
                        const addStyle = add ? getComputedStyle(add) : null;
                        const dragStyle = drag ? getComputedStyle(drag) : null;
                        const contentStyle = getComputedStyle(content);
                        const firstText = block?.innerText || '';
                        return {
                            pageLeft: pageBox.left,
                            pageRight: pageBox.right,
                            contentLeft: contentBox.left,
                            contentWidth: contentBox.width,
                            handleLeft: handleBox.left,
                            handleRight: handleBox.right,
                            addDisplay: addStyle?.display || '',
                            dragDisplay: dragStyle?.display || '',
                            addWidth: addBox?.width ?? 0,
                            addHeight: addBox?.height ?? 0,
                            dragWidth: dragBox?.width ?? 0,
                            dragHeight: dragBox?.height ?? 0,
                            menuWidth: menuBox.width,
                            menuHeight: menuBox.height,
                            contentOverflow: contentStyle.overflow,
                            scrollWidth: document.documentElement.scrollWidth,
                            viewportWidth: window.innerWidth,
                            firstWordBroken: firstText.split(/\s+/).some(word => word.includes('\n') || word.includes('\u200b'))
                        };
                    }
                    """);

                Assert.IsTrue(geometry.HandleLeft >= geometry.PageLeft - 0.5,
                    $"handle left {geometry.HandleLeft} stays inside the page ({geometry.PageLeft}..{geometry.PageRight}) at {width}");
                Assert.IsTrue(geometry.HandleRight <= geometry.PageRight + 0.5,
                    $"handle right {geometry.HandleRight} stays inside the page ({geometry.PageLeft}..{geometry.PageRight}) at {width}");
                Assert.AreNotEqual("hidden", geometry.ContentOverflow, "page content must not clip the handle");
                Assert.IsTrue(geometry.ScrollWidth <= geometry.ViewportWidth + 1,
                    $"the document never scrolls sideways (scrollWidth {geometry.ScrollWidth}, viewport {geometry.ViewportWidth})");
                Assert.IsTrue(geometry.ContentWidth >= 44,
                    $"the text column keeps a usable min width ({geometry.ContentWidth}) at {width}");

                var minTarget = touch ? 43.5 : 23.5;
                Assert.IsTrue(geometry.MenuWidth >= minTarget && geometry.MenuHeight >= minTarget,
                    $"menu grip is a {(touch ? 44 : 24)} px target ({geometry.MenuWidth}×{geometry.MenuHeight}) at {width}");

                var pageWidth = geometry.PageRight - geometry.PageLeft;
                var oneGrip = pageWidth <= 640.5;
                if (oneGrip)
                {
                    Assert.AreEqual("none", geometry.AddDisplay,
                        $"add collapses on a {pageWidth:0} px page (viewport {width})");
                    Assert.AreEqual("none", geometry.DragDisplay,
                        $"drag collapses on a {pageWidth:0} px page (viewport {width})");
                    if (width <= 390)
                        Assert.IsFalse(geometry.FirstWordBroken, $"no mid-word break at {width}");
                }
                else
                {
                    Assert.AreNotEqual("none", geometry.AddDisplay, $"add stays on a {pageWidth:0} px page (viewport {width})");
                    Assert.AreNotEqual("none", geometry.DragDisplay, $"drag stays on a {pageWidth:0} px page (viewport {width})");
                    Assert.IsTrue(geometry.AddWidth >= minTarget && geometry.AddHeight >= minTarget,
                        $"add is a {(touch ? 44 : 24)} px target ({geometry.AddWidth}×{geometry.AddHeight})");
                    Assert.IsTrue(geometry.DragWidth >= minTarget && geometry.DragHeight >= minTarget,
                        $"drag is a {(touch ? 44 : 24)} px target ({geometry.DragWidth}×{geometry.DragHeight})");
                }

                if (width == 390)
                {
                    await AssertMenusStayInViewportAsync(page);
                }

                var theme = dark ? "dark" : "light";
                await ShotAsync(page, page.Locator(".tm-notion-page").First, $"handle-{theme}-{width}");
                await AssertAxeAsync(page, ".tm-notion-handle", $"notion handle {theme} {width}");
                await page.Context.CloseAsync();
            }
        }
    }

    private static async Task RevealHandleAsync(IPage page, ILocator block, bool touch)
    {
        if (touch)
        {
            await block.TapAsync();
        }
        else
        {
            await block.HoverAsync();
        }

        var editable = block.Locator("[contenteditable='true']").First;
        if (await editable.CountAsync() > 0)
        {
            await editable.FocusAsync();
        }
        else
        {
            await block.FocusAsync();
        }
    }

    private static async Task AssertMenusStayInViewportAsync(IPage page)
    {
        var block = page.Locator("[data-notion-block]").First;
        var menuBtn = block.Locator(".tm-notion-handle__menu").First;
        await menuBtn.ClickAsync();
        var ctx = page.Locator(".tm-notion-ctx").First;
        await ctx.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 5_000 });
        await WaitForAnimationsToFinishAsync(page, ".tm-overlay-panel-sheet, .tm-overlay-panel");
        await WaitForLayoutToSettleAsync(page, ".tm-notion-ctx");
        await AssertInViewportAsync(page, ".tm-notion-ctx", "block context menu");
        await page.Keyboard.PressAsync("Escape");

        // "/" in a heading with existing text inserts a character; the slash menu opens from an
        // empty paragraph, same path as NotionPhase7SurfacesE2ETests.TypeSlashAsync.
        var para = page.Locator(".tm-notion-paragraph[contenteditable='true']").First;
        if (await para.CountAsync() > 0)
        {
            await para.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 5_000 });
            await para.ScrollIntoViewIfNeededAsync();
            var touch = await page.EvaluateAsync<bool>("() => navigator.maxTouchPoints > 0");
            if (touch)
                await para.TapAsync();
            else
                await para.ClickAsync();
            await page.Keyboard.PressAsync("End");
            await page.Keyboard.PressAsync("Enter");
            await page.WaitForTimeoutAsync(1_000);
            await page.Keyboard.TypeAsync("/");
            var slash = page.Locator(".tm-notion-slash").First;
            await slash.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
            await WaitForAnimationsToFinishAsync(page, ".tm-overlay-panel-sheet, .tm-overlay-panel");
            await WaitForLayoutToSettleAsync(page, ".tm-notion-slash");
            await AssertInViewportAsync(page, ".tm-notion-slash", "slash menu");
            await page.Keyboard.PressAsync("Escape");
        }
    }

    private static async Task AssertInViewportAsync(IPage page, string selector, string label)
    {
        var box = await page.Locator(selector).First.BoundingBoxAsync();
        Assert.IsNotNull(box, $"{label} should be measurable");
        var viewport = page.ViewportSize!;
        Assert.IsTrue(box.X >= -1 && box.Y >= -1
            && box.X + box.Width <= viewport.Width + 1
            && box.Y + box.Height <= viewport.Height + 1,
            $"{label} stays inside the {viewport.Width}×{viewport.Height} viewport (x={box.X}, y={box.Y}, w={box.Width}, h={box.Height})");
    }

    private async Task<IPage> OpenAsync(int width, int height, bool touch)
    {
        using var http = DemoApiTestHttp.CreateClient();
        try { await http.PostAsync("https://localhost:5100/api/notion/reset", null); }
        catch { /* API may not be running; ignore */ }

        var context = await CreateContextAsync(width, height, touch, isMobile: touch);
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}/notion-editor");
        await page.WaitForSelectorAsync(".tm-notion-page", new PageWaitForSelectorOptions { Timeout = 30_000 });
        await page.WaitForTimeoutAsync(800);
        return page;
    }

    private async Task ShotAsync(IPage page, ILocator surface, string name)
    {
        await page.Mouse.MoveAsync(1, 1);
        await page.WaitForTimeoutAsync(200);
        var path = Path.Combine(ShotDir, name + ".png");
        await surface.ScreenshotAsync(new LocatorScreenshotOptions { Path = path, Type = ScreenshotType.Png });
        Assert.IsTrue(new FileInfo(path).Length > 2048, $"{name} screenshot must be larger than 2 KB");
    }

    private static async Task AssertAxeAsync(IPage page, string selector, string label)
    {
        var results = await page.Locator(selector).First.RunAxe(new AxeRunOptions
        {
            ResultTypes = [ResultType.Violations],
        });
        var violations = results.Violations
            .Where(v => v.Impact is "critical" or "serious" or "moderate")
            .Where(v => v.Id is not "region" and not "landmark-one-main" and not "page-has-heading-one")
            .Select(v => $"{v.Impact}: {v.Id} - {v.Help}")
            .ToArray();
        Assert.AreEqual(0, violations.Length, $"axe violations on the {label}:" + Environment.NewLine + string.Join(Environment.NewLine, violations));
    }

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "TempoBlazor.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root was not found.");
    }

    private sealed class HandleGeometry
    {
        public double PageLeft { get; set; }
        public double PageRight { get; set; }
        public double ContentLeft { get; set; }
        public double ContentWidth { get; set; }
        public double HandleLeft { get; set; }
        public double HandleRight { get; set; }
        public string AddDisplay { get; set; } = string.Empty;
        public string DragDisplay { get; set; } = string.Empty;
        public double AddWidth { get; set; }
        public double AddHeight { get; set; }
        public double DragWidth { get; set; }
        public double DragHeight { get; set; }
        public double MenuWidth { get; set; }
        public double MenuHeight { get; set; }
        public string ContentOverflow { get; set; } = string.Empty;
        public double ScrollWidth { get; set; }
        public double ViewportWidth { get; set; }
        public bool FirstWordBroken { get; set; }
    }
}
