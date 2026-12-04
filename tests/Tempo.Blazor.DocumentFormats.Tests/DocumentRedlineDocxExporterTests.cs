using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using FluentAssertions;
using Tempo.Blazor.DocumentEditor.Models;
using Tempo.Blazor.DocumentEditor.Services;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using Tempo.Blazor.DocumentFormats.Docx;
using Tempo.Blazor.DocumentFormats.Redline;

namespace Tempo.Blazor.DocumentFormats.Tests;

/// <summary>
/// Redline DOCX contract: exporting a compare result must produce a Word document whose changes are
/// real w:ins / w:del tracked changes (with author and date), so Word and the DOCX importer both
/// see them as reviewable revisions.
/// </summary>
public class DocumentRedlineDocxExporterTests
{
    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

    [Fact]
    public async Task Export_ChangedText_WritesInsAndDelTrackedChanges()
    {
        var result = new DocumentCompareResult
        {
            Success = true,
            BaseDocument = Document("v1", "Cena je 100 Kč"),
            CompareDocument = Document("v2", "Cena je 200 Kč"),
            Changes =
            [
                new DocumentCompareBlockChange
                {
                    Kind = DocumentCompareChangeKind.Changed,
                    BlockId = "b1",
                    OldText = "Cena je 100 Kč",
                    NewText = "Cena je 200 Kč",
                    TextDiff = new DocumentTextDiffResult
                    {
                        Segments =
                        [
                            new DocumentTextDiffSegment { Kind = DocumentTextDiffSegmentKind.Unchanged, Text = "Cena je" },
                            new DocumentTextDiffSegment { Kind = DocumentTextDiffSegmentKind.Removed, Text = "100" },
                            new DocumentTextDiffSegment { Kind = DocumentTextDiffSegmentKind.Added, Text = "200" },
                            new DocumentTextDiffSegment { Kind = DocumentTextDiffSegmentKind.Unchanged, Text = "Kč" },
                        ],
                    },
                },
            ],
        };

        // The segments are what DocumentTextDiffHelper produces: the whitespace between two segments is folded away (AttachedToPrevious says when there was none).
        var export = await new DocumentRedlineDocxExporter().ExportAsync(result, new DocumentRedlineOptions
        {
            Author = new DocumentEditorAuthor { Id = "compare", DisplayName = "Porovnání" },
            Timestamp = new DateTimeOffset(2026, 7, 18, 12, 0, 0, TimeSpan.Zero),
        });

        export.Content.Length.Should().BeGreaterThan(500);
        var body = ReadDocumentXml(export.Content);

        var inserted = body.Descendants(W + "ins").ToList();
        var deleted = body.Descendants(W + "del").ToList();
        inserted.Should().NotBeEmpty("added diff text must become w:ins");
        deleted.Should().NotBeEmpty("removed diff text must become w:del");
        inserted.SelectMany(ins => ins.Descendants(W + "t")).Select(t => t.Value).Should().Contain(" 200", "the separating space travels inside the inserted run");
        // Deleted runs use w:delText inside w:del - never w:t (Word's own files, and the schema, say so).
        deleted.SelectMany(del => del.Descendants(W + "delText")).Select(node => node.Value).Should().Contain(" 100");
        deleted.SelectMany(del => del.Descendants(W + "t")).Should().BeEmpty("text inside a w:del is w:delText");
        inserted.SelectMany(ins => ins.Descendants(W + "delText")).Should().BeEmpty("an insertion keeps w:t");
        inserted[0].Attribute(W + "author")!.Value.Should().Be("Porovnání");
    }

    [Fact]
    public async Task Export_DeletedLinkedText_WritesDelTextInsideTheHyperlink_AndOtherInsertionsKeepText()
    {
        var source = Document("link", string.Empty);
        source.Blocks[0].Content = new ParagraphBlockContent
        {
            Inlines =
            [
                new TextRun { Text = "Old link", Marks = [new InlineMark { Type = InlineMarkType.Link, Link = new LinkMarkData { Href = "https://example.test/" } }, new InlineMark { Type = InlineMarkType.Revision, RevisionId = "rev-del" }] },
                new TextRun { Text = " new", Marks = [new InlineMark { Type = InlineMarkType.Revision, RevisionId = "rev-ins" }] },
            ],
        };
        source.Revisions.Add(new DocumentRevision { Id = "rev-del", Type = DocumentRevisionType.Deletion, Author = new DocumentRevisionAuthor { DisplayName = "Reviewer" } });
        source.Revisions.Add(new DocumentRevision { Id = "rev-ins", Type = DocumentRevisionType.Insertion, Author = new DocumentRevisionAuthor { DisplayName = "Reviewer" } });

        var export = await new DocumentDocxExporter().ExportAsync(source);
        var body = ReadDocumentXml(export.Content);

        var del = body.Descendants(W + "del").Should().ContainSingle().Subject;
        del.Descendants(W + "hyperlink").Should().ContainSingle("the link sits inside the deletion");
        del.Descendants(W + "delText").Select(t => t.Value).Should().Equal("Old link");
        del.Descendants(W + "t").Should().BeEmpty();
        body.Descendants(W + "ins").Descendants(W + "t").Select(t => t.Value).Should().Equal(" new");
    }

    [Fact]
    public async Task Import_ReadsWordStyleDelText_AsADeletedRevisionRun()
    {
        // What Word writes: <w:del><w:r><w:delText xml:space="preserve"> world</w:delText></w:r></w:del>
        using var stream = new MemoryStream();
        using (var word = WordprocessingDocument.Create(stream, DocumentFormat.OpenXml.WordprocessingDocumentType.Document))
        {
            var main = word.AddMainDocumentPart();
            main.Document = new DocumentFormat.OpenXml.Wordprocessing.Document(new DocumentFormat.OpenXml.Wordprocessing.Body(
                new DocumentFormat.OpenXml.Wordprocessing.Paragraph(
                    new DocumentFormat.OpenXml.Wordprocessing.Run(new DocumentFormat.OpenXml.Wordprocessing.Text("Hello") { Space = DocumentFormat.OpenXml.SpaceProcessingModeValues.Preserve }),
                    new DocumentFormat.OpenXml.Wordprocessing.DeletedRun(new DocumentFormat.OpenXml.Wordprocessing.Run(new DocumentFormat.OpenXml.Wordprocessing.DeletedText(" world") { Space = DocumentFormat.OpenXml.SpaceProcessingModeValues.Preserve }))
                    { Id = "7", Author = "Word", Date = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc) },
                    new DocumentFormat.OpenXml.Wordprocessing.InsertedRun(new DocumentFormat.OpenXml.Wordprocessing.Run(new DocumentFormat.OpenXml.Wordprocessing.Text(" there") { Space = DocumentFormat.OpenXml.SpaceProcessingModeValues.Preserve }))
                    { Id = "8", Author = "Word", Date = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc) },
                    new DocumentFormat.OpenXml.Wordprocessing.Run(new DocumentFormat.OpenXml.Wordprocessing.Text(".")))));
            main.Document.Save();
        }

        var imported = await new DocumentDocxImporter().ImportAsync(new MemoryStream(stream.ToArray()));

        var runs = imported.Document.Blocks.Select(block => block.Content).OfType<ParagraphBlockContent>().SelectMany(paragraph => paragraph.Inlines).OfType<TextRun>().ToList();
        runs.Select(run => run.Text).Should().Equal("Hello", " world", " there", ".");
        runs[1].Marks.Should().Contain(mark => mark.Type == InlineMarkType.Revision, "the deleted run keeps its revision mark");
        imported.Document.Revisions.Should().Contain(revision => revision.Type == DocumentRevisionType.Deletion);
    }

    [Fact]
    public async Task RoundTrip_RedlineExportThenImport_KeepsTheDeletedTextAndTheRevisionKinds()
    {
        var result = new DocumentCompareResult
        {
            Success = true,
            BaseDocument = Document("v1", "Hello world."),
            CompareDocument = Document("v2", "Hello there."),
            Changes =
            [
                new DocumentCompareBlockChange
                {
                    Kind = DocumentCompareChangeKind.Changed,
                    BlockId = "b1",
                    OldText = "Hello world.",
                    NewText = "Hello there.",
                    TextDiff = DocumentTextDiffHelper.Diff("Hello world.", "Hello there."),
                },
            ],
        };

        var export = await new DocumentRedlineDocxExporter().ExportAsync(result);
        var imported = await new DocumentDocxImporter().ImportAsync(new MemoryStream(export.Content));

        var runs = imported.Document.Blocks.Select(block => block.Content).OfType<ParagraphBlockContent>().SelectMany(paragraph => paragraph.Inlines).OfType<TextRun>().ToList();
        string.Concat(runs.Select(run => run.Text)).Should().Be("Hello world there.", "the deleted word is still there, struck, before the inserted one");
        runs.Where(run => run.Marks.Any(mark => mark.Type == InlineMarkType.Revision)).Select(run => run.Text.Trim()).Should().Equal("world", "there");
        imported.Document.Revisions.Select(revision => revision.Type).Should().BeEquivalentTo([DocumentRevisionType.Deletion, DocumentRevisionType.Insertion]);
    }

    [Fact]
    public async Task Export_RedlineOutput_PassesTheOpenXmlValidator()
    {
        var result = new DocumentCompareResult
        {
            Success = true,
            BaseDocument = Document("v1", "Hello world."),
            CompareDocument = Document("v2", "Hello there."),
            Changes =
            [
                new DocumentCompareBlockChange { Kind = DocumentCompareChangeKind.Changed, BlockId = "b1", OldText = "Hello world.", NewText = "Hello there.", TextDiff = DocumentTextDiffHelper.Diff("Hello world.", "Hello there.") },
            ],
        };

        var export = await new DocumentRedlineDocxExporter().ExportAsync(result);

        using var stream = new MemoryStream(export.Content);
        using var word = WordprocessingDocument.Open(stream, false);
        new OpenXmlValidator().Validate(word).Select(error => $"{error.Path?.XPath}: {error.Description}").Should().BeEmpty("w:t under w:del is a schema error Word repairs");
    }

    private static DocumentEditorDocument Document(string suffix, string text)
    {
        var document = DocumentEditorDocument.Empty();
        document.DocumentId = $"redline-docx-{suffix}";
        document.Blocks =
        [
            new DocumentBlock
            {
                Id = "b1",
                Type = DocumentBlockType.Paragraph,
                Order = 1,
                Content = new ParagraphBlockContent { Inlines = [new TextRun { Text = text }] },
            },
        ];
        return document;
    }

    private static XElement ReadDocumentXml(byte[] docxBytes)
    {
        using var archive = new ZipArchive(new MemoryStream(docxBytes), ZipArchiveMode.Read);
        var entry = archive.GetEntry("word/document.xml")!;
        using var reader = new StreamReader(entry.Open(), Encoding.UTF8);
        return XElement.Parse(reader.ReadToEnd());
    }
}
