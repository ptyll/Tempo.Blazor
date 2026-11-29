using System.Text.Json;
using FluentAssertions;
using Tempo.Blazor.Components.DocumentEditor;
using Tempo.Blazor.DocumentEditor.Models;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

/// <summary>
/// Redesign plan 146c7e1b, phase 18 (decision DE-STATUS-COUNTS-ONE-SOURCE): the status bar's word count has ONE definition, asserted twice. This is the C# side
/// (<c>TmDocumentEditor.CountWords</c> over a <see cref="DocumentEditorDocument"/>); the node side is <c>annotations-state.test.mjs</c> (<c>countModelWords</c> over the
/// canvas model). Both build their model from the neutral spec of <c>tests/TestData/document-editor/word-count-cases.json</c>, so a change of one counter that
/// is not mirrored in the other fails a test on the side that was not changed.
/// </summary>
public class TmDocumentEditorWordCountParityTests
{
    public static IEnumerable<object[]> Cases()
    {
        using var json = JsonDocument.Parse(File.ReadAllText(FixturePath()));
        foreach (var item in json.RootElement.GetProperty("cases").EnumerateArray())
        {
            yield return [item.GetProperty("name").GetString()!, item.GetRawText()];
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void CountWords_MatchesTheSharedFixture(string name, string caseJson)
    {
        using var json = JsonDocument.Parse(caseJson);
        var spec = json.RootElement;

        var document = BuildDocument(spec);

        TmDocumentEditor.CountWords(document).Should().Be(spec.GetProperty("expected").GetInt32(), name);
    }

    private static DocumentEditorDocument BuildDocument(JsonElement spec)
    {
        var document = DocumentEditorDocument.Empty("word-count");
        var sectionId = document.Sections[0].Id;
        document.Blocks = [];
        foreach (var item in spec.GetProperty("body").EnumerateArray())
        {
            document.Blocks.Add(item.ValueKind == JsonValueKind.Array
                ? Paragraph(sectionId, item)
                : Table(sectionId, item.GetProperty("table")));
        }

        if (spec.TryGetProperty("headers", out var headers))
        {
            document.HeadersFooters = headers.EnumerateArray().Select(header => new DocumentHeaderFooter
            {
                Type = DocumentHeaderFooterType.Footer,
                Blocks = header.EnumerateArray().Select(paragraph => Paragraph(sectionId, paragraph)).ToList(),
            }).ToList();
        }

        return document;
    }

    private static DocumentBlock Paragraph(string sectionId, JsonElement inlines) => new()
    {
        Id = Guid.NewGuid().ToString("N"),
        SectionId = sectionId,
        Type = DocumentBlockType.Paragraph,
        Content = new ParagraphBlockContent { Inlines = inlines.EnumerateArray().Select(Inline).ToList() },
    };

    private static DocumentBlock Table(string sectionId, JsonElement rows) => new()
    {
        Id = Guid.NewGuid().ToString("N"),
        SectionId = sectionId,
        Type = DocumentBlockType.Table,
        Content = new TableBlockContent
        {
            Rows = rows.EnumerateArray().Select(row => new TableRowContent
            {
                Cells = row.EnumerateArray().Select(cell => new TableCellContent
                {
                    Blocks = cell.EnumerateArray().Select(paragraph => Paragraph(sectionId, paragraph)).ToList(),
                }).ToList(),
            }).ToList(),
        },
    };

    private static InlineContent Inline(JsonElement inline)
    {
        var kind = inline.GetProperty("t").GetString();
        string? Text(string name) => inline.TryGetProperty(name, out var value) ? value.GetString() : null;
        return kind switch
        {
            "text" => new TextRun { Text = Text("text") ?? string.Empty },
            "token" => new TokenRun { Key = "token", DisplayName = Text("displayName") ?? string.Empty },
            "field" => new DocumentFieldRun
            {
                FieldType = Enum.Parse<DocumentFieldType>(Text("fieldType")!),
                FallbackText = Text("fallbackText"),
                DisplayText = Text("displayText"),
            },
            // The text of a drawing / text box payload is never part of the word count (the alt text stands for it here).
            "drawing" => new DocumentDrawingRun { AltText = Text("text") },
            _ => throw new InvalidOperationException($"Unknown inline kind '{kind}'."),
        };
    }

    private static string FixturePath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "TempoBlazor.slnx")))
        {
            directory = directory.Parent;
        }

        directory.Should().NotBeNull();
        return Path.Combine(directory!.FullName, "tests", "TestData", "document-editor", "word-count-cases.json");
    }
}
