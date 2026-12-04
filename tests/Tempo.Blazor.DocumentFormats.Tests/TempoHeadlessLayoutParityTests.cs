using System.Text;
using System.Text.Json;
using FluentAssertions;
using Tempo.Blazor.DocumentEditor.Models;
using Tempo.Blazor.DocumentFormats.HeadlessLayout;
using Tempo.Blazor.DocumentFormats.Pdf;
using Tempo.Reporting.Engine.Pdf;
using Xunit.Abstractions;

namespace Tempo.Blazor.DocumentFormats.Tests;

/// <summary>
/// Phase 3 of the headless document runtime: parity between the headless layout and the canvas
/// export contract. A committed multi-page Czech contract document
/// (TestData/headless-parity-document.json) is laid out through the Jint-hosted service with
/// deterministic Skia advance tables and must match the layout parity fixture CAPTURED FROM THE BROWSER
/// canvas engine (layout-snapshot-parity-fixture.json, how to regenerate it: see the comment above the
/// first fact) in page box (0.01 px), page-1 text and line geometry, line count and page count (within the
/// whole-pixel-metrics model described there), reproduce the
/// committed headless snapshot byte-for-byte (headless-parity-snapshot-fixture.json, also
/// replayed through Node in scripts/headless-parity-crossruntime.test.mjs), and flow through
/// TempoDocumentPdfRenderer into a PDF whose pages and block positions stay within 1 pt.
/// Regenerate the committed headless document / request / snapshot with TEMPO_REGENERATE_HEADLESS_PARITY_FIXTURE=1 (the browser fixture is NOT part of that set).
/// </summary>
public class TempoHeadlessLayoutParityTests(ITestOutputHelper output)
{
    private const string DocumentFileName = "headless-parity-document.json";
    private const string RequestFileName = "headless-parity-request.json";
    private const string SnapshotFileName = "headless-parity-snapshot-fixture.json";
    private const int ArticleCount = 12;
    private const int ClausesPerArticle = 37;

    private static readonly string FontPath =
        Path.Combine(AppContext.BaseDirectory, "TestData", "Fonts", "DancingScript-VariableFont_wght.ttf");

    private static IReadOnlyList<ReportPdfFontFace> CreateFonts()
        => [new ReportPdfFontFace("Dancing Script", 400, "normal", File.ReadAllBytes(FontPath))];

    // ── Task: deterministic metrics — headless output vs the layout captured from the BROWSER canvas engine ──────────────────
    // layout-snapshot-parity-fixture.json is a CAPTURE OF THE REAL BROWSER ENGINE (decision DE-LAYOUT-FIXTURE-FROM-BROWSER, redesign plan 146c7e1b, phase 23):
    // the SAME document as headless-parity-document.json, laid out by the canvas engine in Chromium with the SAME face (Dancing Script, ONE weight-400 face; the
    // app's own variable face is blocked in the capture), exactly as the editor posts it with its PDF export. It is never produced by the headless code - that would
    // make this test compare the headless layout with itself. The sidecar layout-snapshot-parity-fixture.capture.json records where it was captured (user agent, OS,
    // browser version, the dominant line pitch, the face descriptors); the test prints it.
    //
    // HOW TO REGENERATE (LINUX ONLY - the capture is Inconclusive elsewhere; after an intentional change of the canvas layout or of the parity document, which is
    // regenerated first with TEMPO_REGENERATE_HEADLESS_PARITY_FIXTURE=1, see RegenerateFixturesIfRequested):
    //     TM_WRITE_BASELINES=1 dotnet test tests/Tempo.Blazor.E2E --filter "ClassName~DocumentEditorLayoutFixtureCaptureE2ETests"
    // The Playwright capture spec seeds the document into the demo API, aborts the font request of the app's lazy variable "Dancing Script" signature face, registers the
    // test face through FontFace and asserts it is the only loaded Dancing Script face, opens the editor, exports the PDF and keeps the layoutSnapshotJson of the export
    // request (pretty-printed). It re-measures the captured runs in the page and fails when they were measured with a fallback. Its evidence (first page, metadata) lands in
    // tests/Tempo.Blazor.E2E/__screenshots__/document-editor-redesign/phase-23/.
    //
    // WHY NOT EQUALITY: Chromium on Linux measures glyph advances and the font ascent/descent on whole pixels (font hinting); the headless layout uses the exact advance
    // tables. The line pitch is ceil((ascent + descent) * 1.15), so the rounded ascent/descent give a smaller pitch than the exact ones (19 px against 21 px on this
    // document: Chromium reports ascent 13 and descent 3 for the face at 14.67 px, the exact values are 13.50 and 4.11 - see bodyFontMetrics in the sidecar - so ceil(16 * 1.15) = 19 against ceil(17.60 * 1.15) = 21), the browser fits more lines on a page (19 pages against 21), and the slightly different advances wrap most lines at another word (the headless layout
    // fits more words per line; the number of lines is nevertheless the same within 2 %). The live pagination parity of a host that registers the metric-compatible font is
    // asserted by the E2E DocumentEditorHeadlessExportParityE2ETests (decision DE-EXPORT-PARITY-HOST-FONTS). This test therefore pins, against the capture:
    //   - the page box, within 0.01 px (both sides are the exact A4 points-to-px size);
    //   - page 1: the words of the text, the x of the first run of every line (1 pt) and the baseline of every line (1 pt plus one measured pitch difference per line);
    //   - the dominant line pitch (the difference is bounded and explains the page count);
    //   - the total number of text lines (2 %) and the page count (what the pitch difference predicts, +/- 1 page).

    private const double PageBoxTolerancePx = 0.01;
    private const double OnePointInPx = 4.0 / 3.0;
    private const double MaxPitchDifferencePx = 2.0;
    private const int ComparedLines = 26;

    private sealed record TextLine(double Baseline, string Text, double FirstRunX);

    private static List<TextLine> TextLines(JsonElement page)
        => page.GetProperty("commands").EnumerateArray()
            .Where(command => command.GetProperty("type").GetString() == "text")
            .GroupBy(command => Math.Round(command.GetProperty("baseline").GetDouble(), 2))
            .OrderBy(group => group.Key)
            .Select(group =>
            {
                var runs = group.OrderBy(command => command.GetProperty("x").GetDouble()).ToList();
                return new TextLine(
                    group.Key,
                    string.Concat(runs.Select(run => run.GetProperty("text").GetString())).Trim(),
                    runs[0].GetProperty("x").GetDouble());
            })
            .ToList();

    private static double DominantPitch(IReadOnlyList<TextLine> lines)
        => lines.Zip(lines.Skip(1), (previous, next) => Math.Round(next.Baseline - previous.Baseline, 2))
            .GroupBy(delta => delta)
            .OrderByDescending(group => group.Count())
            .First().Key;

    private static string[] Words(IEnumerable<TextLine> lines)
        => lines.SelectMany(line => line.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToArray();

    [Fact]
    public void HeadlessLayout_ReproducesTheCommittedLayoutFixture_PageCountAndGeometry()
    {
        RegenerateFixturesIfRequested();

        var testData = Path.Combine(AppContext.BaseDirectory, "TestData");
        using var browserFixture = JsonDocument.Parse(File.ReadAllText(Path.Combine(testData, "layout-snapshot-parity-fixture.json")));
        using var captureInfo = JsonDocument.Parse(File.ReadAllText(Path.Combine(testData, "layout-snapshot-parity-fixture.capture.json")));
        var platform = captureInfo.RootElement.GetProperty("capturePlatform");
        output.WriteLine(
            $"layout fixture captured on {platform.GetProperty("os").GetString()} with Chromium {platform.GetProperty("browserVersion").GetString()} " +
            $"({platform.GetProperty("userAgent").GetString()}), line pitch {platform.GetProperty("pitchPx").GetDouble()} px");

        var browserPageCount = browserFixture.RootElement.GetProperty("pageCount").GetInt32();
        var browserPages = browserFixture.RootElement.GetProperty("pages").EnumerateArray().ToList();
        var browserPage = browserPages[0];

        // The fixture must be the browser capture of the parity document (Dancing Script runs, a flowing document), not a stale capture of another one.
        browserPageCount.Should().BeGreaterThan(10, "the committed layout fixture is the browser capture of the multi-page parity document");
        browserPage.GetProperty("commands").EnumerateArray()
            .Where(command => command.GetProperty("type").GetString() == "text")
            .Select(command => command.GetProperty("fontFamily").GetString())
            .Should().OnlyContain(family => family == "Dancing Script",
                "the browser capture lays the parity document out with the Dancing Script face (see the header of this test)");

        using var service = new JintDocumentLayoutEngine();
        var snapshotJson = service.GenerateLayoutSnapshotJson(LoadParityDocument(), fonts: CreateFonts());
        using var snapshot = JsonDocument.Parse(snapshotJson);
        var headlessPages = snapshot.RootElement.GetProperty("pages").EnumerateArray().ToList();

        // Page box: both sides carry the exact A4 points-to-px size (793.7013 x 1122.52 px), so the box is compared at 0.01 px, page by page.
        foreach (var page in headlessPages.Concat(browserPages))
        {
            page.GetProperty("width").GetDouble().Should().BeApproximately(
                browserPage.GetProperty("width").GetDouble(), PageBoxTolerancePx, "the page box must match the browser capture within 0.01 px");
            page.GetProperty("height").GetDouble().Should().BeApproximately(
                browserPage.GetProperty("height").GetDouble(), PageBoxTolerancePx, "the page box must match the browser capture within 0.01 px");
        }

        var browserLines = TextLines(browserPage);
        var headlessLines = TextLines(headlessPages[0]);
        var browserPitch = DominantPitch(browserLines);
        var headlessPitch = DominantPitch(headlessLines);
        output.WriteLine($"dominant line pitch: browser {browserPitch} px, headless {headlessPitch} px");
        browserPitch.Should().Be(platform.GetProperty("pitchPx").GetDouble(), "the sidecar must describe the committed fixture");
        var pitchDifference = Math.Abs(browserPitch - headlessPitch);
        pitchDifference.Should().BeLessThanOrEqualTo(MaxPitchDifferencePx,
            "whole-pixel browser ascent/descent against exact advance tables may differ by this much and no more");

        // Page 1 text: the same words in the same order (the lines wrap at another word, so the words are compared, not the lines).
        const int ComparedWords = 150;
        Words(browserLines).Take(ComparedWords).Should().Equal(
            Words(headlessLines).Take(ComparedWords), "page 1 must carry the same text in the same order");

        // Page 1 geometry of the first lines: the left edge of every line within 1 pt, the baselines within 1 pt plus ONE measured pitch difference per line
        // (the heading line counts as one more step: its own height differs as well).
        for (var index = 0; index < ComparedLines; index++)
        {
            headlessLines[index].FirstRunX.Should().BeApproximately(
                browserLines[index].FirstRunX, OnePointInPx, $"line {index}: the first run must start at the same x within 1 pt");
            headlessLines[index].Baseline.Should().BeApproximately(
                browserLines[index].Baseline, OnePointInPx + (index + 1) * pitchDifference,
                $"line {index}: the baseline may drift by one measured pitch difference per line");
        }

        // The number of text lines of the whole document, and the page count the pitch difference predicts.
        var browserLineTotal = browserPages.Sum(page => TextLines(page).Count);
        var headlessLineTotal = headlessPages.Sum(page => TextLines(page).Count);
        output.WriteLine($"text lines: browser {browserLineTotal}, headless {headlessLineTotal}; pages: browser {browserPageCount}, headless {headlessPages.Count}");
        headlessLineTotal.Should().BeInRange(
            (int)Math.Floor(browserLineTotal * 0.98), (int)Math.Ceiling(browserLineTotal * 1.02),
            "the number of text lines must agree within 2 %");
        var predictedPages = (int)Math.Ceiling(browserPageCount * headlessPitch / browserPitch);
        headlessPages.Count.Should().BeInRange(
            predictedPages - 1, predictedPages + 1,
            "the headless page count must be what the line pitch difference predicts (browser pages x headless pitch / browser pitch), +/- 1 page");
    }

    [Fact]
    public void HeadlessLayout_ReproducesCommittedHeadlessSnapshot()
    {
        RegenerateFixturesIfRequested();

        using var service = new JintDocumentLayoutEngine();
        var snapshotJson = service.GenerateLayoutSnapshotJson(LoadParityDocument(), fonts: CreateFonts());

        var committed = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", SnapshotFileName))
            .Replace("\r\n", "\n", StringComparison.Ordinal);
        if (OperatingSystem.IsWindows())
        {
            // The fixture is generated on Windows — byte determinism holds per platform.
            snapshotJson.Should().Be(
                committed,
                "the headless snapshot must be byte-deterministic against the committed fixture — " +
                "regenerate via TEMPO_REGENERATE_HEADLESS_PARITY_FIXTURE=1 after intentional layout changes");
            return;
        }

        // Other platforms: Skia's font scaler backend (FreeType vs DirectWrite) yields advance
        // differences of ~1e-5 font units, so positions can differ in the last rounded decimal.
        // Compare structurally with a tight tolerance instead of byte-for-byte.
        AssertSnapshotsEquivalent(snapshotJson, committed, coordinateTolerance: 0.1);
    }

    [Fact]
    public void CommittedRequestFixture_MatchesTheServiceRequestPayload()
    {
        RegenerateFixturesIfRequested();

        using var service = new JintDocumentLayoutEngine();
        var requestJson = service.BuildRequestJson(LoadParityDocument(), null, CreateFonts());

        var committed = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", RequestFileName))
            .Replace("\r\n", "\n", StringComparison.Ordinal);
        if (OperatingSystem.IsWindows())
        {
            requestJson.Should().Be(
                committed,
                "the committed request fixture feeds the Node cross-runtime parity test and must match the live payload");
            return;
        }

        // Non-Windows: the model part must match exactly; the font advance tables carry the
        // platform scaler noise (~1e-5 font units per advance).
        using var live = JsonDocument.Parse(requestJson);
        using var fixture = JsonDocument.Parse(committed);
        JsonSerializer.Serialize(live.RootElement.GetProperty("model")).Should().Be(
            JsonSerializer.Serialize(fixture.RootElement.GetProperty("model")),
            "the canvas model payload is font-independent and must match on every platform");
        AssertAdvanceTablesEquivalent(
            live.RootElement.GetProperty("fontTables"),
            fixture.RootElement.GetProperty("fontTables"),
            advanceTolerance: 0.05);
    }

    private static void AssertSnapshotsEquivalent(string actualJson, string expectedJson, double coordinateTolerance)
    {
        using var actual = JsonDocument.Parse(actualJson);
        using var expected = JsonDocument.Parse(expectedJson);

        actual.RootElement.GetProperty("pageCount").GetInt32().Should().Be(
            expected.RootElement.GetProperty("pageCount").GetInt32(), "page breaking must match across platforms");

        var actualPages = actual.RootElement.GetProperty("pages").EnumerateArray().ToList();
        var expectedPages = expected.RootElement.GetProperty("pages").EnumerateArray().ToList();
        actualPages.Should().HaveCount(expectedPages.Count);

        for (var pageIndex = 0; pageIndex < actualPages.Count; pageIndex++)
        {
            var actualCommands = actualPages[pageIndex].GetProperty("commands").EnumerateArray().ToList();
            var expectedCommands = expectedPages[pageIndex].GetProperty("commands").EnumerateArray().ToList();
            actualCommands.Should().HaveCount(expectedCommands.Count, $"page {pageIndex} must carry the same commands");

            for (var index = 0; index < actualCommands.Count; index++)
            {
                var actualCommand = actualCommands[index];
                var expectedCommand = expectedCommands[index];
                actualCommand.GetProperty("type").GetString().Should().Be(expectedCommand.GetProperty("type").GetString());
                if (expectedCommand.TryGetProperty("text", out var expectedText))
                {
                    actualCommand.GetProperty("text").GetString().Should().Be(expectedText.GetString());
                }

                foreach (var coordinate in new[] { "x", "y", "baseline", "width", "height" })
                {
                    if (!expectedCommand.TryGetProperty(coordinate, out var expectedValue)
                        || expectedValue.ValueKind != JsonValueKind.Number)
                    {
                        continue;
                    }

                    actualCommand.GetProperty(coordinate).GetDouble().Should().BeApproximately(
                        expectedValue.GetDouble(), coordinateTolerance,
                        $"page {pageIndex} command {index} '{coordinate}' must match within scaler noise");
                }
            }
        }
    }

    private static void AssertAdvanceTablesEquivalent(JsonElement actual, JsonElement expected, double advanceTolerance)
    {
        var actualFaces = actual.GetProperty("faces").EnumerateArray().ToList();
        var expectedFaces = expected.GetProperty("faces").EnumerateArray().ToList();
        actualFaces.Should().HaveCount(expectedFaces.Count);

        for (var index = 0; index < actualFaces.Count; index++)
        {
            var actualFace = actualFaces[index];
            var expectedFace = expectedFaces[index];
            actualFace.GetProperty("family").GetString().Should().Be(expectedFace.GetProperty("family").GetString());
            actualFace.GetProperty("unitsPerEm").GetInt32().Should().Be(expectedFace.GetProperty("unitsPerEm").GetInt32());

            var actualAdvances = actualFace.GetProperty("advances");
            foreach (var advance in expectedFace.GetProperty("advances").EnumerateObject())
            {
                actualAdvances.TryGetProperty(advance.Name, out var actualValue).Should().BeTrue(
                    $"code point {advance.Name} must exist on every platform");
                actualValue.GetDouble().Should().BeApproximately(
                    advance.Value.GetDouble(), advanceTolerance,
                    $"advance for code point {advance.Name} must match within scaler noise");
            }
        }
    }

    // ── Task: real fonts — headless snapshot → TempoDocumentPdfRenderer → PDF ──────────────────

    [Fact]
    public void HeadlessSnapshot_RendersToPdf_WithPageAndBlockPositionParity()
    {
        RegenerateFixturesIfRequested();

        using var service = new JintDocumentLayoutEngine();
        var snapshotJson = service.GenerateLayoutSnapshotJson(LoadParityDocument(), fonts: CreateFonts());
        using var snapshot = JsonDocument.Parse(snapshotJson);
        var pageCount = snapshot.RootElement.GetProperty("pageCount").GetInt32();

        var renderer = new TempoDocumentPdfRenderer(new TempoDocumentPdfRendererOptions { Fonts = CreateFonts() });
        var pdf = renderer.Render(new DocumentPdfExportRequest
        {
            DocumentId = "headless-parity",
            Document = LoadParityDocument(),
            LayoutSnapshotJson = snapshotJson,
        });

        Encoding.ASCII.GetString(pdf, 0, 5).Should().Be("%PDF-");
        var mediaBoxes = ExtractMediaBoxes(Encoding.Latin1.GetString(pdf));
        mediaBoxes.Should().HaveCount(pageCount, "the PDF must inherit the headless pagination");
        foreach (var box in mediaBoxes)
        {
            var parts = box.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            // 794×1123 CSS px × 0.75 = 595.5 × 842.25 pt; the task tolerance is < 1 pt.
            double.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture).Should().BeApproximately(595.5, 1.0);
            double.Parse(parts[3], System.Globalization.CultureInfo.InvariantCulture).Should().BeApproximately(842.25, 1.0);
        }

        // Block position parity: every translated text command must sit within 1 pt of the canvas
        // layout position recorded in the snapshot (CSS px × 0.75 = pt).
        var translated = TempoDocumentPdfRenderer.TranslateLayoutSnapshot(snapshotJson);
        var snapshotTexts = snapshot.RootElement.GetProperty("pages")[0].GetProperty("commands").EnumerateArray()
            .Where(command => command.GetProperty("type").GetString() == "text")
            .ToList();
        var translatedTexts = translated.Pages[0].Commands
            .Where(command => command.Type == Tempo.Reporting.Engine.Snapshot.ReportSnapshotCommandType.TextRun)
            .ToList();

        translatedTexts.Should().HaveCount(snapshotTexts.Count, "no text command may be dropped on the way to the PDF");
        for (var index = 0; index < snapshotTexts.Count; index++)
        {
            var expectedX = snapshotTexts[index].GetProperty("x").GetDouble();
            var expectedBaseline = snapshotTexts[index].GetProperty("baseline").GetDouble();
            translatedTexts[index].X.Should().BeApproximately(expectedX, 1.0 / 0.75, "block x within 1 pt");
            (translatedTexts[index].Baseline ?? translatedTexts[index].Y).Should().BeApproximately(
                expectedBaseline, 1.0 / 0.75, "block baseline within 1 pt");
        }
    }

    // ── Fixture generation ─────────────────────────────────────────────────────────────────────

    private static DocumentEditorDocument LoadParityDocument()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "TestData", DocumentFileName);
        File.Exists(path).Should().BeTrue(
            $"the parity document must be committed — regenerate via TEMPO_REGENERATE_HEADLESS_PARITY_FIXTURE=1 ({DocumentFileName})");
        return DocumentEditorJson.Deserialize(File.ReadAllText(path));
    }

    private static void RegenerateFixturesIfRequested()
    {
        if (Environment.GetEnvironmentVariable("TEMPO_REGENERATE_HEADLESS_PARITY_FIXTURE") != "1")
        {
            return;
        }

        var document = CreateParityDocument();
        using var service = new JintDocumentLayoutEngine();
        var requestJson = service.BuildRequestJson(document, null, CreateFonts());
        var snapshotJson = service.GenerateLayoutSnapshotJson(document, fonts: CreateFonts());

        var testData = SourceTestDataPath();
        File.WriteAllText(Path.Combine(testData, DocumentFileName), DocumentEditorJson.Serialize(document));
        File.WriteAllText(Path.Combine(testData, RequestFileName), requestJson);
        File.WriteAllText(Path.Combine(testData, SnapshotFileName), snapshotJson);

        using var snapshot = JsonDocument.Parse(snapshotJson);
        Console.WriteLine($"headless parity fixture regenerated: pageCount={snapshot.RootElement.GetProperty("pageCount").GetInt32()}");
    }

    // Deterministic Czech contract-like document tuned so the headless layout with the Dancing
    // Script advance tables paginates to 21 pages (the browser capture of the same document: 20, see the tolerance above).
    private static DocumentEditorDocument CreateParityDocument()
    {
        var document = DocumentEditorDocument.Empty("headless-parity-doc");
        document.Metadata.Title = "Smlouva o dílo — parita headless layoutu";
        document.Theme.BodyFontFamily = "Dancing Script";
        document.Blocks =
        [
            new DocumentBlock
            {
                Id = "parity-title",
                Type = DocumentBlockType.Heading,
                Order = 0,
                Content = new HeadingBlockContent { Level = 1, Inlines = [new TextRun { Text = "Smlouva o dílo" }] },
            },
        ];

        for (var article = 1; article <= ArticleCount; article++)
        {
            document.Blocks.Add(new DocumentBlock
            {
                Id = $"parity-article-{article}",
                Type = DocumentBlockType.Heading,
                Order = document.Blocks.Count,
                Content = new HeadingBlockContent { Level = 2, Inlines = [new TextRun { Text = $"Článek {article} — Předmět plnění" }] },
            });

            // 12 articles of 37 clauses land on 21 pages (20 in the browser capture of the same document). (Since the page-flow fix of redesign
            // phase 18 a paragraph split at the page foot no longer pushes the next one a page further, so the document needs this much text where
            // 6 articles of 6 clauses used to fill 21 pages.)
            var clauseCount = ClausesPerArticle;
            for (var clause = 1; clause <= clauseCount; clause++)
            {
                document.Blocks.Add(new DocumentBlock
                {
                    Id = $"parity-article-{article}-clause-{clause}",
                    Type = DocumentBlockType.Paragraph,
                    Order = document.Blocks.Count,
                    Content = new ParagraphBlockContent
                    {
                        Inlines =
                        [
                            new TextRun
                            {
                                Text = $"{article}.{clause} Zhotovitel se zavazuje provést dílo řádně a včas, " +
                                    "příliš žluťoučký kůň úpěl ďábelské ódy a objednatel se zavazuje dílo převzít " +
                                    "a zaplatit sjednanou cenu dle podmínek této smlouvy.",
                            },
                        ],
                    },
                });
            }
        }

        return document;
    }

    private static string SourceTestDataPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "TempoBlazor.slnx")))
        {
            directory = directory.Parent;
        }

        directory.Should().NotBeNull();
        return Path.Combine(directory!.FullName, "tests", "Tempo.Blazor.DocumentFormats.Tests", "TestData");
    }

    private static List<string> ExtractMediaBoxes(string pdfText)
    {
        var boxes = new List<string>();
        var index = 0;
        while ((index = pdfText.IndexOf("/MediaBox [", index, StringComparison.Ordinal)) >= 0)
        {
            var end = pdfText.IndexOf(']', index);
            boxes.Add(pdfText[(index + "/MediaBox [".Length)..end].Trim());
            index = end;
        }

        return boxes;
    }
}
