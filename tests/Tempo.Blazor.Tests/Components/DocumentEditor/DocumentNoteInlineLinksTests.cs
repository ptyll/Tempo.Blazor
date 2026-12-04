using System.Text.Json;
using FluentAssertions;
using Tempo.Blazor.Components.DocumentEditor;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

/// <summary>
/// Redesign plan 146c7e1b, phase 50 (decision <c>DE-REFLOW-NOTES-RICH-INLINE</c>): the hyperlink allow-list of a note. The engine (<c>isSafeNoteHref</c> in <c>reflow-notes.mjs</c>) and the host
/// (<see cref="DocumentNoteInlineLinks"/>) read the SAME vector file, <c>tests/TestData/document-editor/note-href-vectors.json</c>, so the two cannot drift apart.
/// </summary>
public sealed class DocumentNoteInlineLinksTests
{
    public static TheoryData<string, string, bool, string?> Vectors()
    {
        var data = new TheoryData<string, string, bool, string?>();
        using var json = JsonDocument.Parse(File.ReadAllText(VectorsPath()));
        foreach (var item in json.RootElement.GetProperty("cases").EnumerateArray())
        {
            data.Add(
                item.GetProperty("name").GetString()!,
                item.GetProperty("href").GetString()!,
                item.GetProperty("safe").GetBoolean(),
                item.TryGetProperty("normalized", out var normalized) ? normalized.GetString() : null);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Vectors))]
    public void TheAllowList_AgreesWithTheSharedVectors(string name, string href, bool safe, string? normalized)
    {
        DocumentNoteInlineLinks.IsSafeHref(href).Should().Be(safe, name);
        if (safe)
        {
            DocumentNoteInlineLinks.Normalize(href).Should().Be(normalized, $"{name}: the emitted href");
        }
    }

    [Fact]
    public void Null_IsNeverSafe_AndNormalizesToEmpty()
    {
        DocumentNoteInlineLinks.IsSafeHref(null).Should().BeFalse();
        DocumentNoteInlineLinks.Normalize(null).Should().BeEmpty();
    }

    [Fact]
    public void Normalize_StripsAsciiControlsAndSpacesAtTheEndsOnly_NeverUnicodeWhitespace()
    {
        DocumentNoteInlineLinks.Normalize("\u0001 \thttps://x.test/ \n").Should().Be("https://x.test/");
        DocumentNoteInlineLinks.Normalize("\u00a0https://x.test/").Should().Be("\u00a0https://x.test/");
        DocumentNoteInlineLinks.Normalize("\ufeffhttps://x.test/").Should().Be("\ufeffhttps://x.test/");
    }

    private static string VectorsPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "TempoBlazor.slnx")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory!.FullName, "tests", "TestData", "document-editor", "note-href-vectors.json");
    }
}
