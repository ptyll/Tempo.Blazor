using System.Text.Json;
using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 48: the floating object card is placed from the ROTATED bounding box of the object and from the rotate handle, which turns with the object
/// (<c>rotatedObjectCardClearance</c>, node-tested at 0 / 45 / 90 / 135 / 180 / 270 degrees). At 0, 45, 90 and 270 degrees the card of the inline picture of the contract demo
/// neither lies on the rotate handle nor on the turned picture. Only with <c>TM_WRITE_BASELINES</c> the captures land in
/// <c>__screenshots__/document-editor-redesign/phase-48/</c> for UX review.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase48E2ETests : WasmTestBase
{
    private const string ContractDocumentId = "contract-demo";
    private const string ObjectId = "contract-inline-image";
    private const string ImageSelector = "[data-canvas-object][data-object-id='" + ObjectId + "']";

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    [TestMethod]
    [Description("The floating object card clears the rotate handle and the turned picture at 0, 45, 90 and 270 degrees (room above: the card is ABOVE)")]
    public async Task ObjectCard_ClearsTheRotateHandleAndTheTurnedPicture_AtAnyRotation()
        => await RunAsync(900, "above", null, new[] { 0, 45, 90, 270 });

    [TestMethod]
    [Description("No room above or below a START-aligned picture: the card stands BESIDE it, right of it - and right of the handle that is on the right at 90 degrees")]
    public async Task ObjectCard_WithNoRoomAboveOrBelow_StandsRightOfAStartAlignedPictureAndItsHandle()
        => await RunAsync(330, "side", "start", new[] { 0, 45, 90 });

    [TestMethod]
    [Description("No room above or below an END-aligned picture (nor to its right): the card stands BESIDE it on the left - and left of the handle that is on the left at 270 degrees")]
    public async Task ObjectCard_WithNoRoomAboveOrBelow_StandsLeftOfAnEndAlignedPictureAndItsHandle()
        => await RunAsync(330, "side", "end", new[] { 0, 45, 270 });

    private async Task RunAsync(int viewportHeight, string expectedPlacement, string? alignment, int[] rotations)
    {
        // The picture is selected in a roomy viewport, then the viewport shrinks to `viewportHeight` (a short one leaves no room above or below the picture).
        var tight = viewportHeight < 900;
        var options = ContextOptions(1600, 900, touch: false);
        options.ReducedMotion = ReducedMotion.Reduce;
        var context = await CreateContextAsync(options);
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}/document-editor?bounded=false&documentId={ContractDocumentId}", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
                && document.querySelector('[data-testid="document-header"]')
            """, 60_000);
        await page.WaitForTimeoutAsync(600);

        var image = await DocumentEditorRedesignPhase2CaptureE2ETests.ScrollToCanvasElementAsync(page, ImageSelector);
        await page.Mouse.ClickAsync((float)image.X, (float)image.Y);
        await Assertions.Expect(page.GetByTestId("document-mini-toolbar")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        if (tight)
        {
            // The document region is ~780 px wide (demo layout + the docked inspector), so a picture in the middle of the page has less than 360 px beside it: align the
            // paragraph to the START (room on the right) or the END (room on the left) first.
            await page.GetByTestId($"document-image-inspector-align-{alignment}").ClickAsync();
            await Assertions.Expect(page.GetByTestId($"document-image-inspector-align-{alignment}")).ToHaveAttributeAsync("aria-checked", "true", new() { Timeout = 10_000 });
            await page.SetViewportSizeAsync(1600, viewportHeight);
        }

        // DE-RIBBON-FOLLOWS-OBJECT-SELECTION (phase 51): the ribbon stays on the selected picture through every rotation - its block style is not the one of the
        // first heading of the document, which the caret used to fall back to after the re-layout.
        var ribbonStyleBefore = await RibbonBlockStyleAsync(page);

        foreach (var rotation in rotations)
        {
            if (rotation != 0)
            {
                await ExecuteCanvasCommandAsync(page, "updateImageLayout", new { objectId = ObjectId, rotation });
                // 270 may be stored as -90: compare the angles modulo a turn
                await WaitForPredicateAsync(page, """
                    target => {
                        const turn = Number(document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-object-rotation') || '0');
                        return Math.abs((((turn - target) % 360) + 540) % 360 - 180) < 0.6;
                    }
                    """, rotation, 10_000);
                // the ribbon below reads the engine's state read-back: wait for the engine itself to show the command's effect first
                await CanvasInteropBridge.WaitForFunctionAsync(page, """
                    target => {
                        const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                        const handle = host?.getAttribute('data-canvas-engine-handle') || '';
                        const image = JSON.parse(window.__tmCanvasInterop.getFormattingStateJson(handle)).image;
                        return !!image && Math.abs((((image.rotation - target) % 360) + 540) % 360 - 180) < 0.6;
                    }
                    """, rotation, new PageWaitForFunctionOptions { Timeout = 10_000 });
            }

            // the picture may have grown past the viewport top / bottom: bring it back into view (the card is fixed to the viewport)
            if (tight)
            {
                await CenterImageInTheVisibleBandAsync(page, viewportHeight);
            }
            else
            {
                await DocumentEditorRedesignPhase2CaptureE2ETests.ScrollToCanvasElementAsync(page, ImageSelector);
            }

            await Assertions.Expect(page.GetByTestId("document-block-style")).ToHaveValueAsync(ribbonStyleBefore.Value, new() { Timeout = 5_000 });
            Assert.AreEqual(ribbonStyleBefore.Text, (await RibbonBlockStyleAsync(page)).Text, $"{rotation}: the ribbon block style stays the one of the selected picture");

            var (card, handle, outline, placement) = await ReadSettledBoxesAsync(page);
            TestContext.WriteLine($"{expectedPlacement} rotation {rotation}: placement={placement} card={Describe(card)} handle={Describe(handle)} outline={Describe(outline)}");
            Assert.AreEqual(expectedPlacement, placement, $"{rotation}: the card is placed {expectedPlacement}");
            Assert.IsFalse(Intersects(card, handle), $"{rotation}: the card does not lie on the rotate handle ({Describe(card)} vs {Describe(handle)})");
            Assert.IsFalse(Intersects(card, outline), $"{rotation}: the card does not lie on the turned picture ({Describe(card)} vs {Describe(outline)})");
            if (expectedPlacement == "side" && rotation == 90)
            {
                Assert.IsTrue(card.Left >= handle.Right, $"90: the handle is on the right, the card starts beyond it ({Describe(card)} vs {Describe(handle)})");
            }
            else if (expectedPlacement == "side" && rotation == 270)
            {
                Assert.IsTrue(card.Right <= handle.Left, $"270: the handle is on the left, the card ends before it ({Describe(card)} vs {Describe(handle)})");
            }

            await CaptureAsync(page, expectedPlacement == "above" ? $"object-card-rotation-{rotation}" : $"object-card-side-{alignment}-rotation-{rotation}");
        }

        await context.CloseAsync();
    }

    private static async Task<(string Value, string Text)> RibbonBlockStyleAsync(IPage page)
    {
        var select = page.GetByTestId("document-block-style");
        var value = await select.InputValueAsync();
        var text = await select.EvaluateAsync<string>("element => element.selectedOptions[0]?.textContent?.trim() ?? ''");
        return (value, text);
    }

    /// <summary>Scrolls the page until the picture's centre is in the middle of the band under the sticky ribbon (about 135 px) and the viewport bottom.</summary>
    private static async Task CenterImageInTheVisibleBandAsync(IPage page, int viewportHeight)
    {
        var target = (135 + viewportHeight) / 2.0;
        var settled = 0;
        for (var attempt = 0; attempt < 24 && settled < 2; attempt++)
        {
            // The canvas mounts the objects of the visible window only: after the viewport shrank the picture can lie outside it and be unmounted, so a missing
            // picture is not a failure but a reason to walk down (null = not mounted right now) and ask again.
            var delta = await page.EvaluateAsync<double?>("""
                ([selector, target]) => {
                    const element = document.querySelector(selector);
                    if (!element) return null;
                    const rect = element.getBoundingClientRect();
                    return rect.top + rect.height / 2 - target;
                }
                """, new object[] { ImageSelector, target });
            if (delta is null)
            {
                await page.EvaluateAsync("() => window.scrollBy(0, Math.round(window.innerHeight * 0.4))");
                await page.WaitForTimeoutAsync(250);
                settled = 0;
                continue;
            }

            if (Math.Abs(delta.Value) < 2)
            {
                settled++;
                await page.WaitForTimeoutAsync(150);
                continue;
            }

            settled = 0;
            await page.EvaluateAsync("d => window.scrollBy(0, d)", delta.Value);
            await page.WaitForTimeoutAsync(250);
        }
    }

    private static bool Intersects(Box a, Box b)
        => a.Left < b.Right - 0.5 && a.Right > b.Left + 0.5 && a.Top < b.Bottom - 0.5 && a.Bottom > b.Top + 0.5;

    private static string Describe(Box box) => $"[{box.Left:N0},{box.Top:N0} .. {box.Right:N0},{box.Bottom:N0}]";

    private sealed record Box(double Left, double Top, double Right, double Bottom);

    /// <summary>The card, the rotate handle and the selection outline once the card has stopped moving (it is re-placed when the selection report arrives).</summary>
    private static async Task<(Box Card, Box Handle, Box Outline, string Placement)> ReadSettledBoxesAsync(IPage page)
    {
        string? previous = null;
        for (var attempt = 0; attempt < 40; attempt++)
        {
            var json = await page.EvaluateAsync<string>("""
                ([objectId]) => {
                    const box = el => { if (!el) return null; const r = el.getBoundingClientRect(); return { left: r.left, top: r.top, right: r.right, bottom: r.bottom }; };
                    const card = document.querySelector('[data-testid="document-mini-toolbar"]');
                    return JSON.stringify({
                        card: box(card),
                        placement: card?.getAttribute('data-placement') || '',
                        handle: box(document.querySelector(`[data-testid="document-canvas-object-rotate-handle"][data-object-id="${objectId}"]`)),
                        outline: box(document.querySelector(`[data-testid="document-canvas-object-selection"][data-object-id="${objectId}"]`)),
                    });
                }
                """, new object[] { ObjectId });
            if (json == previous && !json.Contains("\"card\":null") && !json.Contains("\"handle\":null") && !json.Contains("\"outline\":null"))
            {
                var root = JsonDocument.Parse(json).RootElement;
                return (ToBox(root.GetProperty("card")), ToBox(root.GetProperty("handle")), ToBox(root.GetProperty("outline")), root.GetProperty("placement").GetString() ?? string.Empty);
            }

            previous = json;
            await page.WaitForTimeoutAsync(150);
        }

        Assert.Fail("the card, the rotate handle and the selection outline did not settle: " + previous);
        throw new InvalidOperationException();
    }

    private static Box ToBox(JsonElement element)
        => new(element.GetProperty("left").GetDouble(), element.GetProperty("top").GetDouble(), element.GetProperty("right").GetDouble(), element.GetProperty("bottom").GetDouble());

    private static async Task ExecuteCanvasCommandAsync(IPage page, string commandId, object payload)
    {
        var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        await CanvasInteropBridge.EnsureLoadedAsync(page);
        var changed = await page.EvaluateAsync<bool>(
            """
            ([commandId, json]) => {
                const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                const handle = host?.getAttribute('data-canvas-engine-handle') || '';
                const parsed = JSON.parse(window.__tmCanvasInterop.execCommand(handle, commandId, json) || '{}');
                return parsed?.result?.changed === true;
            }
            """,
            new object[] { commandId, json });
        Assert.IsTrue(changed, $"{commandId} must change the model");
    }

    /// <summary>A viewport capture of the picture, its handle and its card - only when <c>TM_WRITE_BASELINES</c> allows it.</summary>
    private static async Task CaptureAsync(IPage page, string name)
    {
        if (!BaselineGeneratorTestBase.WritesAllowed)
        {
            return;
        }

        await page.Mouse.MoveAsync(1, 1);
        await page.WaitForTimeoutAsync(300);
        await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(OutputDirectory(), name + ".png"), Type = ScreenshotType.Png });
    }

    private static string OutputDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "TempoBlazor.slnx")))
        {
            directory = directory.Parent;
        }

        var path = Path.Combine(directory!.FullName, "tests", "Tempo.Blazor.E2E", "__screenshots__", "document-editor-redesign", "phase-48");
        Directory.CreateDirectory(path);
        return path;
    }
}
