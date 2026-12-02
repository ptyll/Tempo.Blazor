using System.Text.Json;
using Microsoft.Playwright;
using static Tempo.Blazor.E2E.DocumentEditorRedesignE2EHelpers;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 51 (decision <c>DE-RIBBON-FOLLOWS-OBJECT-SELECTION</c>): an image runtime command (rotation, wrap, size, alignment, alt text) re-lays
/// the page out, and the re-layout used to read the text focus parked at the picture's own block as "the caret is gone" and move it to the first text position of the
/// document - so the ribbon (block style, font size) showed the formatting of the first heading while the picture was still selected. The object selection, the
/// inspector's image context and the ribbon now follow the selected picture through every command and every rotation.
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorRedesignPhase51E2ETests : WasmTestBase
{
    private const string ObjectId = "contract-inline-image";
    private const string ImageSelector = "[data-canvas-object][data-object-id='" + ObjectId + "']";

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync() => DocumentEditorE2EReset.ResetAsync();

    [TestMethod]
    [Description("A rotation of the selected picture (0, 45, 90, 180 degrees) keeps the object selection, the image context of the inspector and the ribbon on the picture")]
    public async Task ObjectCard_Rotation_KeepsTheRibbonOnTheSelectedPicture()
    {
        var (context, page) = await OpenWithSelectedPictureAsync();
        var before = await ProbeAsync(page);
        TestContext.WriteLine("selected " + before);
        Assert.IsTrue(before.ObjectSelected, "the picture is selected");
        await CaptureAsync(page, "object-card-rotation-0");

        foreach (var rotation in new[] { 45, 90, 180, 360 })
        {
            await RotateAsync(page, before, rotation);
            var after = await ProbeAsync(page);
            TestContext.WriteLine($"rotated {rotation}: {after}");
            AssertFollowsThePicture(before, after, $"rotation {rotation}");
            Assert.IsTrue(after.ObjectCardVisible, $"{rotation}: the object card is still on the picture");
            if (rotation != 360)
            {
                await CaptureAsync(page, $"object-card-rotation-{rotation}");
            }
        }
        await context.CloseAsync();
    }

    [TestMethod]
    [Description("Wrap, alignment, size and alt text commands of the selected picture keep the object selection and the ribbon on it")]
    public async Task ObjectCard_ImageCommands_KeepTheRibbonOnTheSelectedPicture()
    {
        var (context, page) = await OpenWithSelectedPictureAsync();
        var before = await ProbeAsync(page);

        foreach (var (commandId, payload, engineSettled) in new (string, object, string)[]
        {
            ("setImageWrapMode", new { objectId = ObjectId, wrapMode = "Square" }, "image.wrapMode === 'Square'"),
            ("setImageSize", new { objectId = ObjectId, width = 140, height = 96 }, "Math.round(image.width) === 140 && Math.round(image.height) === 96"),
            ("setImageAltText", new { objectId = ObjectId, altText = "A turned picture" }, "image.altText === 'A turned picture'"),
            ("updateImageLayout", new { objectId = ObjectId, rotation = 30 }, "Math.round(image.rotation) === 30"),
            ("setImageWrapMode", new { objectId = ObjectId, wrapMode = "Inline" }, "image.wrapMode === 'Inline'"),
        })
        {
            await ExecuteCanvasCommandAsync(page, commandId, payload);
            await SettleRibbonAsync(page, before, engineSettled);
            var after = await ProbeAsync(page);
            TestContext.WriteLine($"{commandId}: {after}");
            AssertFollowsThePicture(before, after, commandId);
        }

        await context.CloseAsync();
    }

    [TestMethod]
    [Description("A rotation made with the REAL rotate handle of the selected picture (a pointer drag) keeps the object selection, the image context and the ribbon on the picture")]
    public async Task ObjectCard_RotateHandleDrag_KeepsTheRibbonOnTheSelectedPicture()
    {
        // The inspector's rotation field is read-only and the card has no rotate control: the on-canvas rotate handle is the only UI path to a rotation.
        var (context, page) = await OpenWithSelectedPictureAsync();
        var before = await ProbeAsync(page);
        var handle = page.Locator("[data-testid='document-canvas-object-rotate-handle'][data-object-id='" + ObjectId + "']");
        await Assertions.Expect(handle).ToBeVisibleAsync(new() { Timeout = 10_000 });
        var handleBox = (await handle.BoundingBoxAsync())!;
        var outline = (await page.Locator(ImageSelector).BoundingBoxAsync())!;
        var centerX = outline.X + outline.Width / 2;
        var centerY = outline.Y + outline.Height / 2;
        var radius = Math.Max(centerY - (handleBox.Y + handleBox.Height / 2), 40);

        await page.Mouse.MoveAsync((float)(handleBox.X + handleBox.Width / 2), (float)(handleBox.Y + handleBox.Height / 2));
        await page.Mouse.DownAsync();
        // a quarter turn clockwise: from straight above the centre to straight right of it
        for (var step = 1; step <= 8; step++)
        {
            var angle = Math.PI / 2 * step / 8;
            await page.Mouse.MoveAsync((float)(centerX + radius * Math.Sin(angle)), (float)(centerY - radius * Math.Cos(angle)));
        }

        await page.Mouse.UpAsync();
        await WaitForPredicateAsync(page, """
            () => Math.abs(Number(document.querySelector('[data-testid="document-canvas-engine-root"]')?.getAttribute('data-canvas-object-rotation') || '0')) > 20
            """, 10_000);
        await SettleRibbonAsync(page, before, "Math.abs(image.rotation) > 20");

        var after = await ProbeAsync(page);
        TestContext.WriteLine("dragged " + after);
        AssertFollowsThePicture(before, after, "rotate handle drag");
        await context.CloseAsync();
    }

    [TestMethod]
    [Description("After a rotation a click into BODY text ends the object selection: the focus is in the text and the inspector leaves the image context")]
    public async Task ObjectCard_ClickingIntoBodyText_AfterARotation_EndsTheObjectSelection()
    {
        var (context, page) = await OpenWithSelectedPictureAsync();
        await RotateAsync(page, await ProbeAsync(page), 90);

        // A word of a body block that is on screen: not the header / footer (a single click there is not an edit gesture, a double click enters them), not under the card.
        var point = await page.EvaluateAsync<double[]>("""
            () => {
                const rect = [...document.querySelectorAll('[data-canvas-text-rect]')]
                    .filter(element => !/header|footer/.test(element.getAttribute('data-block-id') || element.getAttribute('data-canvas-block-id') || ''))
                    .map(element => element.getBoundingClientRect())
                    .find(box => box.width > 20 && box.height > 6 && box.top > 190 && box.bottom < window.innerHeight - 30);
                return rect ? [rect.left + rect.width / 2, rect.top + rect.height / 2] : [];
            }
            """);
        Assert.AreEqual(2, point.Length, "a body text word is on screen to click into");
        await page.Mouse.ClickAsync((float)point[0], (float)point[1]);

        await Assertions.Expect(page.GetByTestId("document-mini-toolbar")).ToBeHiddenAsync(new() { Timeout = 10_000 });
        // the inspector follows the debounced state read-back: wait for it to leave the image context, then read everything
        await WaitForPredicateAsync(page, "() => document.querySelector('[data-testid=\"document-side-panel\"]')?.getAttribute('data-context') !== 'image'", 10_000);
        var after = await ProbeAsync(page);
        TestContext.WriteLine("caret " + after);
        Assert.IsFalse(after.ObjectSelected, "a click into body text ends the object selection");
        Assert.AreNotEqual(ObjectId, after.FocusBlockId, "the focus is in the clicked text");
        Assert.IsFalse(after.ImageContext, "the inspector leaves the image context");
        await context.CloseAsync();
    }

    /// <summary>Waits for the engine to report the command's effect (a synchronous predicate over the parked interop module), then for the ribbon (block style, font size) to be the picture's again - no fixed sleep.</summary>
    private static async Task SettleRibbonAsync(IPage page, Probe before, string engineSettled)
    {
        await CanvasInteropBridge.WaitForFunctionAsync(page, $$"""
            () => {
                const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                const handle = host?.getAttribute('data-canvas-engine-handle') || '';
                const image = JSON.parse(window.__tmCanvasInterop.getFormattingStateJson(handle)).image;
                return !!image && ({{engineSettled}});
            }
            """, new PageWaitForFunctionOptions { Timeout = 10_000 });
        var style = page.GetByTestId("document-block-style");
        await Assertions.Expect(style.Locator("option:checked")).ToHaveTextAsync(before.BlockStyle, new() { Timeout = 5_000 });
        await Assertions.Expect(page.GetByTestId("document-font-size")).ToHaveValueAsync(before.FontSize, new() { Timeout = 5_000 });
    }

    private static void AssertFollowsThePicture(Probe before, Probe after, string step)
    {
        Assert.IsTrue(after.ObjectSelected, $"{step}: the object is still selected");
        Assert.AreEqual(ObjectId, after.ObjectId, $"{step}: the same object");
        Assert.AreEqual(after.ObjectBlockId, after.FocusBlockId, $"{step}: the text focus stays parked on the picture, it did not jump to the first text position");
        Assert.AreEqual(before.BlockStyle, after.BlockStyle, $"{step}: the ribbon block style does not turn into the style of another paragraph");
        Assert.AreEqual(before.FontSize, after.FontSize, $"{step}: the ribbon font size does not turn into the one of another paragraph");
        Assert.IsTrue(after.ImageContext, $"{step}: the inspector keeps its image context");
        Assert.AreEqual(ObjectId, after.FormattingImageId, $"{step}: the formatting read-back still names the picture");
    }

    private async Task<(IBrowserContext Context, IPage Page)> OpenWithSelectedPictureAsync()
    {
        var options = ContextOptions(1600, 900, touch: false);
        options.ReducedMotion = ReducedMotion.Reduce;
        var context = await CreateContextAsync(options);
        var page = await context.NewPageAsync();
        await GotoAppReadyAsync(page, $"{BaseUrl}/document-editor?bounded=false&documentId=contract-demo", WaitUntilState.DOMContentLoaded);
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-canvas-text-rect]').length >= 1
                && document.querySelector('[data-testid="document-header"]')
            """, 60_000);
        await page.WaitForTimeoutAsync(600);
        var image = await DocumentEditorRedesignPhase2CaptureE2ETests.ScrollToCanvasElementAsync(page, ImageSelector);
        await page.Mouse.ClickAsync((float)image.X, (float)image.Y);
        await Assertions.Expect(page.GetByTestId("document-mini-toolbar")).ToBeVisibleAsync(new() { Timeout = 10_000 });
        await page.WaitForTimeoutAsync(800);
        return (context, page);
    }

    private static async Task RotateAsync(IPage page, Probe before, int rotation)
    {
        await ExecuteCanvasCommandAsync(page, "updateImageLayout", new { objectId = ObjectId, rotation });
        // 270 may be stored as -90 and 360 as 0: compare the angles modulo a turn, as the engine reports them, then wait for the ribbon to be the picture's again.
        await SettleRibbonAsync(page, before, $"Math.abs((((image.rotation - {rotation}) % 360) + 540) % 360 - 180) < 0.6");
    }

    private sealed record Probe(bool ObjectSelected, string ObjectId, string ObjectBlockId, string FocusBlockId, string? FormattingImageId, string BlockStyle, string FontSize, bool ImageContext, bool ObjectCardVisible);

    /// <summary>The engine's selection and formatting state next to what the ribbon, the inspector and the card show.</summary>
    private static async Task<Probe> ProbeAsync(IPage page)
    {
        await CanvasInteropBridge.EnsureLoadedAsync(page);
        var json = await page.EvaluateAsync<string>("""
            () => {
                const host = document.querySelector('[data-testid="document-canvas-engine-host"]');
                const handle = host?.getAttribute('data-canvas-engine-handle') || '';
                const module = window.__tmCanvasInterop;
                const selection = JSON.parse(module.getSelectionStateJson(handle));
                const formatting = JSON.parse(module.getFormattingStateJson(handle));
                const blockStyle = document.querySelector('[data-testid="document-block-style"]');
                const fontSize = document.querySelector('[data-testid="document-font-size"]');
                return JSON.stringify({
                    objectSelected: selection.objectSelected === true,
                    objectId: selection.objectId || '',
                    objectBlockId: selection.objectBlockId || '',
                    focusBlockId: selection.focusBlockId || '',
                    formattingImageId: formatting.image?.objectId ?? null,
                    blockStyle: blockStyle?.selectedOptions?.[0]?.textContent?.trim() ?? '',
                    fontSize: (fontSize?.value ?? fontSize?.textContent ?? '').toString().trim(),
                    imageContext: document.querySelector('[data-testid="document-side-panel"]')?.getAttribute('data-context') === 'image',
                    objectCardVisible: (() => { const box = document.querySelector('[data-testid="document-mini-toolbar"]')?.getBoundingClientRect(); return !!box && box.width > 0 && box.height > 0; })(),
                });
            }
            """);
        var element = JsonSerializer.Deserialize<JsonElement>(json)!;
        return new Probe(
            element.GetProperty("objectSelected").GetBoolean(),
            element.GetProperty("objectId").GetString() ?? "",
            element.GetProperty("objectBlockId").GetString() ?? "",
            element.GetProperty("focusBlockId").GetString() ?? "",
            element.GetProperty("formattingImageId").ValueKind == JsonValueKind.Null ? null : element.GetProperty("formattingImageId").GetString(),
            element.GetProperty("blockStyle").GetString() ?? "",
            element.GetProperty("fontSize").GetString() ?? "",
            element.GetProperty("imageContext").GetBoolean(),
            element.GetProperty("objectCardVisible").GetBoolean());
    }

    /// <summary>Runs an engine command through the parked, synchronously read interop module (one synchronous evaluate, no page-side promise).</summary>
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

    /// <summary>A viewport capture of the picture, its card and the ribbon - only when <c>TM_WRITE_BASELINES</c> allows it.</summary>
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

        var path = Path.Combine(directory!.FullName, "tests", "Tempo.Blazor.E2E", "__screenshots__", "document-editor-redesign", "phase-51");
        Directory.CreateDirectory(path);
        return path;
    }
}
