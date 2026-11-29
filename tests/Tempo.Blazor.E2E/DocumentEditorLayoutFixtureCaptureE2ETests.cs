using System.Globalization;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Playwright;

namespace Tempo.Blazor.E2E;

/// <summary>
/// Redesign plan 146c7e1b, phase 23 (decision <c>DE-LAYOUT-FIXTURE-FROM-BROWSER</c>): the committed
/// <c>layout-snapshot-parity-fixture.json</c> of <c>Tempo.Blazor.DocumentFormats.Tests</c> is captured from the REAL canvas
/// engine in a REAL browser - never produced by the headless (Jint) layout, which would make the parity test compare the
/// headless layout with itself.
/// <para>
/// The capture lays out the SAME document the headless test uses (<c>TestData/headless-parity-document.json</c>) with the SAME
/// face the headless test registers (Dancing Script, ONE face at weight 400 - the browser synthesizes the bold exactly as the
/// headless advance table does). The app's own variable "Dancing Script" signature face (weight range 400 700) would otherwise
/// compete for the family and, being lazy, be measured as the serif fallback: the spec ABORTS its font request
/// (<c>**/fonts/dancing-script/**</c>) before the page exists, registers the test face through <c>FontFace</c> and asserts that
/// exactly one Dancing Script face is loaded, at weight 400. The editor is opened by an in-app navigation (so the face is in place
/// before the first measurement), exports the PDF and posts the layout snapshot of its canvas (<c>getLayoutSnapshotJson</c>) in the
/// export request; this spec keeps that request body (pretty-printed, nothing else changed).
/// </para>
/// <para>
/// Gated by <c>TM_WRITE_BASELINES</c> and LINUX ONLY (Inconclusive elsewhere): Chromium measures advances and font ascent/descent on
/// whole pixels there, and the parity test's tolerance is calibrated on that. How to regenerate (after an INTENTIONAL change of the
/// canvas layout or the parity document - the parity document itself is regenerated first with
/// <c>TEMPO_REGENERATE_HEADLESS_PARITY_FIXTURE=1</c>):
/// <code>
/// TM_WRITE_BASELINES=1 dotnet test tests/Tempo.Blazor.E2E --filter "ClassName~DocumentEditorLayoutFixtureCaptureE2ETests"
/// dotnet test tests/Tempo.Blazor.DocumentFormats.Tests --filter "ClassName~TempoHeadlessLayoutParityTests"
/// </code>
/// It overwrites <c>tests/Tempo.Blazor.DocumentFormats.Tests/TestData/layout-snapshot-parity-fixture.json</c> and its sidecar
/// <c>layout-snapshot-parity-fixture.capture.json</c> (platform: user agent, OS, browser version, the dominant line pitch, the face
/// descriptors), and writes the evidence (the first page of the editor, the same metadata) to
/// <c>tests/Tempo.Blazor.E2E/__screenshots__/document-editor-redesign/phase-23/</c>.
/// </para>
/// </summary>
[TestClass]
[TestCategory("DocumentEditor")]
[TestCategory("DocumentEditor:CanvasEngine")]
[DoNotParallelize]
public sealed class DocumentEditorLayoutFixtureCaptureE2ETests : BaselineGeneratorTestBase
{
    private const string DocumentId = "layout-parity-doc";
    private const string FontFamily = "Dancing Script";

    [TestInitialize]
    public Task ResetDocumentEditorDemoAsync()
        => DocumentEditorE2EReset.ResetAsync();

    [TestMethod]
    [Description("Lays the headless parity document out in the browser canvas engine and keeps the layout snapshot the editor posts with its PDF export")]
    public async Task CaptureLayoutSnapshotFixtureFromTheBrowserEngine()
    {
        if (!OperatingSystem.IsLinux())
        {
            Assert.Inconclusive("The layout parity fixture is captured on Linux only: the parity test's tolerance is calibrated on Chromium's whole-pixel metrics there.");
        }

        var root = FindRepositoryRootDirectory();
        var testData = Path.Combine(root, "tests", "Tempo.Blazor.DocumentFormats.Tests", "TestData");
        var documentJson = await File.ReadAllTextAsync(Path.Combine(testData, "headless-parity-document.json"));
        var fontBase64 = Convert.ToBase64String(
            await File.ReadAllBytesAsync(Path.Combine(testData, "Fonts", "DancingScript-VariableFont_wght.ttf")));

        await SeedDocumentAsync(documentJson);

        var context = await CreateContextAsync();
        // The app's own variable Dancing Script face (weight 400 700) must not take part: its font request is aborted before any page exists.
        await context.RouteAsync("**/fonts/dancing-script/**", route => route.AbortAsync());
        // The test face is registered BEFORE any page script runs, as the ONE weight-400 face the headless advance table is built from.
        await context.AddInitScriptAsync(
            $$"""
            (() => {
                const data = Uint8Array.from(atob('{{fontBase64}}'), ch => ch.charCodeAt(0));
                const face = new FontFace('{{FontFamily}}', data.buffer, { weight: '400', style: 'normal' });
                window.__tmParityFontReady = face.load().then(() => { document.fonts.add(face); return true; });
            })();
            """);
        var page = await context.NewPageAsync();
        var errors = new List<string>();
        page.PageError += (_, message) => errors.Add($"pageerror: {message}");
        string? exportBody = null;
        page.Request += (_, request) =>
        {
            if (request.Method == "POST"
                && request.Url.Contains($"/api/document-editor/{DocumentId}/export/pdf", StringComparison.Ordinal))
            {
                exportBody = request.PostData;
            }
        };

        await page.SetViewportSizeAsync(1440, 1000);
        // The app boots on a neutral page FIRST: the face finishes loading while it starts, and the editor is then opened by an
        // in-app navigation, so the document is measured with the loaded face (a face that loads after the first measurement
        // leaves the engine's measure cache on the serif fallback).
        await GotoAppReadyAsync(page, $"{BaseUrl}/", WaitUntilState.DOMContentLoaded);
        Assert.IsTrue(await page.EvaluateAsync<bool>("() => window.__tmParityFontReady"), "the Dancing Script face must be loaded before the layout is measured");
        await page.EvaluateAsync(
            "url => window.Blazor.navigateTo(url)",
            $"{BaseUrl}/canvas-engine-host?documentId={DocumentId}&showToolbar=true&preferLocalDraft=false");
        await WaitForPredicateAsync(page, """
            () => document.querySelector('[data-testid="document-canvas-engine-host"][data-canvas-engine-ready="true"]')
                && document.querySelectorAll('[data-testid="document-canvas-page"]').length >= 1
                && document.querySelector('[data-testid="document-ribbon-tab-references"]')
            """, 60_000);

        // Exactly ONE Dancing Script face takes part: the test face, loaded, weight 400 (the app's variable face failed on purpose).
        var faces = await page.EvaluateAsync<string[]>(
            $$"""
            () => [...document.fonts]
                .filter(f => f.family.replace(/["']/g, '') === '{{FontFamily}}')
                .map(f => `${f.weight}|${f.style}|${f.status}`)
            """);
        var loadedFaces = faces.Where(face => face.EndsWith("|loaded", StringComparison.Ordinal)).ToList();
        Assert.AreEqual(1, loadedFaces.Count, $"exactly one Dancing Script face may be loaded, found: {string.Join("; ", faces)}");
        Assert.AreEqual("400|normal|loaded", loadedFaces[0], "the one loaded Dancing Script face must be the weight-400 test face");

        // Settled: the font set is idle and the number of pages the engine renders stopped changing (no fixed sleep).
        await WaitForPredicateAsync(page, "() => document.fonts.status === 'loaded'", 30_000);
        await WaitForStablePageCountAsync(page);
        await page.Locator("[data-testid='document-canvas-page']").First.ScreenshotAsync(new LocatorScreenshotOptions
        {
            Path = Path.Combine(OutputDirectory, "browser-layout-first-page.png"),
        });

        await page.GetByTestId("document-ribbon-tab-references").ClickAsync();
        var exportButton = page.GetByTestId("document-export-pdf");
        await Assertions.Expect(exportButton).ToBeVisibleAsync(new() { Timeout = 15_000 });
        var downloadTask = page.WaitForDownloadAsync(new PageWaitForDownloadOptions { Timeout = 90_000 });
        await exportButton.ClickAsync();
        await downloadTask;

        Assert.IsNotNull(exportBody, "the browser export must post its canvas layout snapshot");
        using var request = JsonDocument.Parse(exportBody);
        Assert.IsTrue(
            request.RootElement.TryGetProperty("layoutSnapshotJson", out var snapshotElement)
            && snapshotElement.ValueKind == JsonValueKind.String,
            "the export request must carry layoutSnapshotJson");
        var snapshotJson = snapshotElement.GetString()!;

        using var snapshot = JsonDocument.Parse(snapshotJson);
        var pageCount = snapshot.RootElement.GetProperty("pageCount").GetInt32();
        var firstPage = snapshot.RootElement.GetProperty("pages")[0];
        Assert.IsTrue(pageCount >= 2, $"the parity document must flow over several pages, the browser laid out {pageCount}");
        Assert.IsTrue(
            firstPage.GetProperty("commands").EnumerateArray().Any(command =>
                command.TryGetProperty("fontFamily", out var family) && family.GetString() == FontFamily),
            "the browser must have measured and drawn the parity document with the Dancing Script face, not a fallback");

        // The snapshot must really be measured with the face: re-measure a few of its text runs in the page with the loaded face.
        var runs = firstPage.GetProperty("commands").EnumerateArray()
            .Where(command => command.GetProperty("type").GetString() == "text" && command.GetProperty("text").GetString()!.Trim().Length > 3)
            .Take(8)
            .Select(command => new
            {
                font = $"{command.GetProperty("fontWeight").GetString()} {command.GetProperty("fontSize").GetDouble().ToString(CultureInfo.InvariantCulture)}px {FontFamily}",
                text = command.GetProperty("text").GetString(),
                width = command.GetProperty("width").GetDouble(),
            })
            .ToList();
        var deviations = await page.EvaluateAsync<double[]>(
            """
            runs => {
                const ctx = document.createElement('canvas').getContext('2d');
                return runs.map(run => { ctx.font = run.font; return Math.abs(ctx.measureText(run.text).width - run.width); });
            }
            """,
            runs);
        Assert.IsTrue(
            runs.Count > 0 && deviations.All(deviation => deviation <= 1.0),
            $"the snapshot runs must be measured with the loaded Dancing Script face (deviation from a fresh measurement in px: {string.Join(", ", deviations)}) - " +
            "a serif fallback means the face was not usable when the layout ran");
        Assert.AreEqual(0, errors.Count, $"Unexpected page errors:{Environment.NewLine}{string.Join(Environment.NewLine, errors)}");

        var userAgent = await page.EvaluateAsync<string>("() => navigator.userAgent");
        // The font metrics the engine's line pitch is built from (ceil((ascent + descent) * 1.15), see font-metrics.mjs), measured as the engine measures them.
        var measured = await page.EvaluateAsync<double[]>(
            $$"""
            () => {
                const ctx = document.createElement('canvas').getContext('2d');
                ctx.font = '14.67px {{FontFamily}}';
                const m = ctx.measureText('Zhotovitel');
                const ascent = m.fontBoundingBoxAscent, descent = m.fontBoundingBoxDescent;
                return [ascent, descent];
            }
            """);
        var bodyFontMetrics = new
        {
            font = $"14.67px {FontFamily}",
            fontBoundingBoxAscent = measured[0],
            fontBoundingBoxDescent = measured[1],
            sum = measured[0] + measured[1],
            pitchFormulaPx = Math.Ceiling((measured[0] + measured[1]) * 1.15),
        };
        var pitch = DominantLinePitch(firstPage);
        var metadata = JsonSerializer.Serialize(
            new
            {
                source = "browser canvas engine (Playwright, Chromium) getLayoutSnapshotJson, posted by the editor with its PDF export",
                documentId = DocumentId,
                document = "tests/Tempo.Blazor.DocumentFormats.Tests/TestData/headless-parity-document.json",
                font = $"{FontFamily} (DancingScript-VariableFont_wght.ttf, ONE face registered through FontFace, weight 400; the app's own variable face is blocked)",
                dancingScriptFaces = faces,
                capturePlatform = new
                {
                    userAgent,
                    os = RuntimeInformation.OSDescription,
                    osArchitecture = RuntimeInformation.OSArchitecture.ToString(),
                    browser = "Chromium",
                    browserVersion = context.Browser?.Version,
                    pitchPx = pitch,
                    bodyFontMetrics,
                },
                pageCount,
                firstPageWidth = firstPage.GetProperty("width").GetDouble(),
                firstPageHeight = firstPage.GetProperty("height").GetDouble(),
                firstPageCommands = firstPage.GetProperty("commands").GetArrayLength(),
            },
            new JsonSerializerOptions { WriteIndented = true });

        // The fixture keeps the editor's snapshot unchanged, only pretty-printed (readable diffs; Czech text stays readable).
        var pretty = JsonSerializer.Serialize(
            snapshot.RootElement,
            new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        await File.WriteAllTextAsync(Path.Combine(testData, "layout-snapshot-parity-fixture.json"), pretty);
        await File.WriteAllTextAsync(Path.Combine(testData, "layout-snapshot-parity-fixture.capture.json"), metadata);
        await File.WriteAllTextAsync(Path.Combine(OutputDirectory, "capture-metadata.json"), metadata);
        TestContext.AddResultFile(Path.Combine(OutputDirectory, "capture-metadata.json"));
    }

    /// <summary>The dominant baseline-to-baseline distance (px) of the text lines of a page: the mode of the rounded deltas.</summary>
    private static double DominantLinePitch(JsonElement page)
    {
        var baselines = page.GetProperty("commands").EnumerateArray()
            .Where(command => command.GetProperty("type").GetString() == "text")
            .Select(command => Math.Round(command.GetProperty("baseline").GetDouble(), 2))
            .Distinct()
            .Order()
            .ToList();
        return baselines.Zip(baselines.Skip(1), (previous, next) => Math.Round(next - previous, 2))
            .GroupBy(delta => delta)
            .OrderByDescending(group => group.Count())
            .First().Key;
    }

    private static async Task WaitForStablePageCountAsync(IPage page)
    {
        var deadline = DateTime.UtcNow.AddSeconds(30);
        int? previous = null;
        var stableSamples = 0;
        while (DateTime.UtcNow < deadline && stableSamples < 4)
        {
            var count = await page.Locator("[data-testid='document-canvas-page']").CountAsync();
            stableSamples = count == previous ? stableSamples + 1 : 0;
            previous = count;
            await page.WaitForFunctionAsync("() => new Promise(resolve => requestAnimationFrame(() => setTimeout(resolve, 150)))");
        }

        Assert.IsTrue(stableSamples >= 4, "the number of rendered pages did not settle");
    }

    private static async Task SeedDocumentAsync(string documentJson)
    {
        using var http = DemoApiTestHttp.CreateClient();
        var body = $$"""{"documentId":"{{DocumentId}}","concurrencyMode":2,"document":{{documentJson}}}""";
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        var response = await http.PutAsync($"api/document-editor/{DocumentId}", content);
        Assert.IsTrue(response.IsSuccessStatusCode, $"seeding the parity document failed: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
    }

    private static string OutputDirectory
    {
        get
        {
            var directory = Path.Combine(
                FindRepositoryRootDirectory(),
                "tests", "Tempo.Blazor.E2E", "__screenshots__", "document-editor-redesign", "phase-23");
            Directory.CreateDirectory(directory);
            return directory;
        }
    }

    private static string FindRepositoryRootDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "TempoBlazor.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Repository root was not found.");
    }
}
